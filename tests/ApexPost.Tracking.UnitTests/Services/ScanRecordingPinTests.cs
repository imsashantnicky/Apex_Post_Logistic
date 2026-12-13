using ApexPost.Application.Tracking;
using ApexPost.Domain.Tracking;
using ApexPost.Tracking.UnitTests.Support;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace ApexPost.Tracking.UnitTests.Services;

/// <summary>
/// Pins every branch of <c>ShipmentTrackingService.TryRecordAsync</c> (the per-scan decision of an upload) before
/// its SonarQube S3776 refactor: each rejection reason, the order of the checks, the repeat of the current status,
/// the forward move, the domain refusal and the one-load-per-shipment cache. The refactor must keep all of them green.
/// </summary>
[Trait("Category", "Unit")]
public sealed class ScanRecordingPinTests
{
    private const int MinutesPastTheAgeLimit = -((TrackingOptions.DefaultMaxScanAgeHours * 60) + 1);

    private readonly Mock<ITrackedShipmentRepository> _shipments = new();
    private readonly Mock<ITrackingQueries> _queries = new();
    private readonly Mock<ITrackingUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICurrentCourier> _courier = new();
    private readonly ShipmentTrackingService _service;

    public ScanRecordingPinTests()
    {
        _courier.Setup(courier => courier.CourierId).Returns(TestData.CourierId);
        _shipments
            .Setup(repository => repository.FindStoredScanIdsAsync(
                It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<string>(StringComparer.Ordinal));
        _service = new ShipmentTrackingService(
            _shipments.Object,
            _queries.Object,
            _unitOfWork.Object,
            _courier.Object,
            new FakeTimeProvider(FixedTimeProvider.Default),
            TestData.ScanAge());
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task UploadScansAsync_MalformedTrackingNumber_RejectsWithFormatReasonWithoutLoading()
    {
        // Arrange
        var scan = TestData.Scan(ScanType.Pickup, trackingNumber: "APX-1");

        // Act
        var result = await _service.UploadScansAsync([scan], Ct);

        // Assert
        AssertRejected(result, scan, "Tracking number must be APX- followed by 8 digits.");
        _shipments.Verify(
            repository => repository.FindAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UploadShipmentScansAsync_ScanOfAnotherShipment_RejectsWithShipmentReason()
    {
        // Arrange
        ViewExists();
        var scan = TestData.Scan(ScanType.Pickup, trackingNumber: TestData.OtherTrackingNumber);

        // Act
        var result = await _service.UploadShipmentScansAsync(TestData.TrackingNumber, [scan], Ct);

        // Assert
        AssertRejected(result, scan, "The scan is for APX-10000002, not for shipment APX-10000001.");
    }

    [Fact]
    public async Task UploadShipmentScansAsync_OtherShipmentAndTooOld_ReportsShipmentReasonFirst()
    {
        // Arrange
        ViewExists();
        var scan = TestData.Scan(
            ScanType.Pickup,
            trackingNumber: TestData.OtherTrackingNumber,
            minutesAfterNow: MinutesPastTheAgeLimit);

        // Act
        var result = await _service.UploadShipmentScansAsync(TestData.TrackingNumber, [scan], Ct);

        // Assert
        AssertRejected(result, scan, "The scan is for APX-10000002, not for shipment APX-10000001.");
    }

    [Fact]
    public async Task UploadScansAsync_ScanOlderThanLimit_RejectsWithAgeReasonWithoutLoading()
    {
        // Arrange
        FindReturns(ShipmentIn(ShipmentStatus.Created));
        var scan = TestData.Scan(ScanType.Pickup, minutesAfterNow: MinutesPastTheAgeLimit);

        // Act
        var result = await _service.UploadScansAsync([scan], Ct);

        // Assert
        AssertRejected(result, scan, "Scan is older than 72 hours.");
        _shipments.Verify(
            repository => repository.FindAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UploadScansAsync_UnknownTrackingNumber_RejectsAsUnknown()
    {
        // Arrange
        FindReturns(null);
        var scan = TestData.Scan(ScanType.Pickup);

        // Act
        var result = await _service.UploadScansAsync([scan], Ct);

        // Assert
        AssertRejected(result, scan, "Unknown tracking number.");
    }

    [Theory]
    [InlineData(ShipmentStatus.InTransit, ScanType.Pickup, "from InTransit to PickedUp")]
    [InlineData(ShipmentStatus.Delivered, ScanType.Delivered, "from Delivered to Delivered")]
    [InlineData(ShipmentStatus.Failed, ScanType.Failed, "from Failed to Failed")]
    [InlineData(ShipmentStatus.Delivered, ScanType.InTransit, "from Delivered to InTransit")]
    public async Task UploadScansAsync_BackwardOrAfterFinalScan_RejectsWithTransitionReason(
        ShipmentStatus current,
        ScanType type,
        string move)
    {
        // Arrange
        var shipment = ShipmentIn(current);
        FindReturns(shipment);
        var scan = TestData.Scan(type);

        // Act
        var result = await _service.UploadScansAsync([scan], Ct);

        // Assert
        AssertRejected(result, scan, $"A {type} scan cannot move shipment APX-10000001 {move}.");
        Assert.Equal(current, shipment.Status);
    }

    [Fact]
    public async Task UploadScansAsync_ScanRepeatsCurrentStatus_AcceptsAndKeepsStatus()
    {
        // Arrange
        var shipment = ShipmentIn(ShipmentStatus.InTransit);
        FindReturns(shipment);

        // Act
        var result = await _service.UploadScansAsync([TestData.Scan(ScanType.InTransit)], Ct);

        // Assert
        Assert.Equal(1, result.Accepted);
        Assert.Empty(result.Rejected);
        Assert.Equal(ShipmentStatus.InTransit, shipment.Status);
        _shipments.Verify(repository => repository.AddScan(It.IsAny<TrackingScan>()), Times.Once);
    }

    [Fact]
    public async Task UploadScansAsync_ForwardScan_AcceptsAndMovesShipment()
    {
        // Arrange
        var shipment = ShipmentIn(ShipmentStatus.Created);
        FindReturns(shipment);

        // Act
        var result = await _service.UploadScansAsync([TestData.Scan(ScanType.Pickup)], Ct);

        // Assert
        Assert.Equal(1, result.Accepted);
        Assert.Equal(ShipmentStatus.PickedUp, shipment.Status);
        _unitOfWork.Verify(unitOfWork => unitOfWork.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UploadScansAsync_MalformedCourierId_RejectsWithDomainMessageAndKeepsStatus()
    {
        // Arrange
        var shipment = ShipmentIn(ShipmentStatus.Created);
        FindReturns(shipment);
        var scan = TestData.Scan(ScanType.Pickup, courierId: "CR-1");

        // Act
        var result = await _service.UploadScansAsync([scan], Ct);

        // Assert
        AssertRejected(result, scan, "Courier id must be CR- followed by 3 digits.");
        Assert.Equal(ShipmentStatus.Created, shipment.Status);
        _shipments.Verify(repository => repository.AddScan(It.IsAny<TrackingScan>()), Times.Never);
    }

    [Fact]
    public async Task UploadScansAsync_TwoScansOfOneShipment_LoadsShipmentOnceAndAppliesBoth()
    {
        // Arrange
        var shipment = ShipmentIn(ShipmentStatus.Created);
        FindReturns(shipment);
        var pickup = TestData.Scan(ScanType.Pickup, minutesAfterNow: -2);
        var inTransit = TestData.Scan(ScanType.InTransit, minutesAfterNow: -1);

        // Act
        var result = await _service.UploadScansAsync([inTransit, pickup], Ct);

        // Assert
        Assert.Equal(2, result.Accepted);
        Assert.Equal(ShipmentStatus.InTransit, shipment.Status);
        _shipments.Verify(
            repository => repository.FindAsync(TestData.TrackingNumber, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static void AssertRejected(ScanUploadResult result, ScanUpload scan, string reason)
    {
        Assert.Equal(0, result.Accepted);
        Assert.Equal(0, result.DuplicatesSkipped);
        Assert.Equal(new RejectedScan(scan.ScanId, reason), Assert.Single(result.Rejected));
    }

    private void FindReturns(TrackedShipment? shipment) =>
        _shipments
            .Setup(repository => repository.FindAsync(TestData.TrackingNumber, It.IsAny<CancellationToken>()))
            .ReturnsAsync(shipment);

    private void ViewExists() =>
        _queries
            .Setup(queries => queries.FindAsync(TestData.TrackingNumber, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ShipmentView(
                TestData.TrackingNumber,
                "Mia Example",
                "+44 20 7946 0001",
                "1 Harbour Road",
                "Harbour Point",
                2.5m,
                ShipmentStatus.Created,
                TestData.Now,
                TrackedShipment.FirstVersion,
                null));

    private static TrackedShipment ShipmentIn(ShipmentStatus status)
    {
        var shipment = TestData.Shipment();
        if (status != ShipmentStatus.Created)
        {
            shipment.MoveTo(status);
        }

        return shipment;
    }
}
