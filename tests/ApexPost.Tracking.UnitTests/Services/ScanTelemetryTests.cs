using System.Diagnostics;
using System.Diagnostics.Metrics;
using ApexPost.Application.Exceptions;
using ApexPost.Application.Tracking;
using ApexPost.Domain.Tracking;
using ApexPost.Tracking.UnitTests.Support;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace ApexPost.Tracking.UnitTests.Services;

/// <summary>
/// <see cref="InstrumentedShipmentTrackingService"/>: one <c>scans.upload</c> span per batch from the
/// <c>ApexPost.Scans</c> source and the <c>apexpost.scans.uploaded</c> counter by batch size bucket and result.
/// A <see cref="MeterListener"/> and an <see cref="ActivityListener"/> record what a collector would receive.
/// </summary>
[Trait("Category", "Unit")]
public sealed class ScanTelemetryTests : IDisposable
{
    private readonly Mock<IShipmentTrackingService> _inner = new();
    private readonly ServiceProvider _services = new ServiceCollection().AddMetrics().BuildServiceProvider();
    private readonly MeterListener _meters = new();
    private readonly ActivityListener _spans;
    private readonly List<(long Value, string Bucket, string Result)> _counted = [];
    private readonly List<Activity> _stopped = [];
    private readonly InstrumentedShipmentTrackingService _service;

    public ScanTelemetryTests()
    {
        var meterFactory = _services.GetRequiredService<IMeterFactory>();
        var telemetry = new ScanTelemetry(meterFactory);
        _meters.InstrumentPublished = (instrument, listener) =>
        {
            if (ReferenceEquals(instrument.Meter.Scope, meterFactory)
                && instrument.Name == ScanTelemetry.UploadedCounter)
            {
                listener.EnableMeasurementEvents(instrument);
            }
        };
        _meters.SetMeasurementEventCallback<long>((_, value, tags, _) => _counted.Add((
            value,
            Tag(tags, ScanTelemetry.BatchSizeBucketTag),
            Tag(tags, ScanTelemetry.ResultTag))));
        _meters.Start();
        _spans = new ActivityListener
        {
            ShouldListenTo = source => source.Name == ScanTelemetry.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = _stopped.Add,
        };
        ActivitySource.AddActivityListener(_spans);
        _service = new InstrumentedShipmentTrackingService(_inner.Object, telemetry);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task UploadScansAsync_AnsweredBatch_CountsEachResultAndTagsTheSpan()
    {
        // Arrange
        var scans = Batch(12);
        var result = new ScanUploadResult(9, 2, [new RejectedScan("scan::x", "Scan is older than 72 hours.")]);
        _inner.Setup(inner => inner.UploadScansAsync(scans, It.IsAny<CancellationToken>())).ReturnsAsync(result);

        // Act
        var answer = await _service.UploadScansAsync(scans, Ct);

        // Assert
        Assert.Same(result, answer);
        Assert.Equal(
            [(9L, "11-50", ScanTelemetry.Accepted), (2L, "11-50", ScanTelemetry.Duplicate),
                (1L, "11-50", ScanTelemetry.Rejected)],
            _counted);
        var span = Assert.Single(_stopped);
        Assert.Equal(ScanTelemetry.UploadSpan, span.OperationName);
        Assert.Equal(12, span.GetTagItem(ScanTelemetry.BatchSizeTag));
        Assert.Equal(9, span.GetTagItem("apexpost.scans.accepted"));
        Assert.Equal(ActivityStatusCode.Unset, span.Status);
    }

    [Fact]
    public async Task UploadShipmentScansAsync_RefusedBatch_CountsAllAsFailedAndMarksTheSpanAsError()
    {
        // Arrange
        var scans = Batch(1);
        _inner
            .Setup(inner => inner.UploadShipmentScansAsync(
                TestData.TrackingNumber,
                scans,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ForbiddenException("Courier CR-101 cannot upload scan scan::x."));

        // Act
        var upload = () => _service.UploadShipmentScansAsync(TestData.TrackingNumber, scans, Ct);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(upload);
        Assert.Equal([(1L, "1", ScanTelemetry.Failed)], _counted);
        var span = Assert.Single(_stopped);
        Assert.Equal(ActivityStatusCode.Error, span.Status);
        Assert.Equal(typeof(ForbiddenException).FullName, span.GetTagItem("error.type"));
    }

    [Fact]
    public async Task GetAsync_NotAnUpload_PassesThroughWithoutTelemetry()
    {
        // Arrange
        _inner.Setup(inner => inner.GetAsync(TestData.TrackingNumber, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("Shipment APX-10000001 does not exist."));

        // Act
        var get = () => _service.GetAsync(TestData.TrackingNumber, Ct);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(get);
        Assert.Empty(_counted);
        Assert.Empty(_stopped);
    }

    [Theory]
    [InlineData(0, "0")]
    [InlineData(1, "1")]
    [InlineData(2, "2-10")]
    [InlineData(10, "2-10")]
    [InlineData(11, "11-50")]
    [InlineData(50, "11-50")]
    [InlineData(51, "51-100")]
    [InlineData(100, "51-100")]
    [InlineData(101, "101+")]
    public void BucketOf_BatchSizeAtEachBoundary_ReturnsItsBucket(int batchSize, string expected)
    {
        // Arrange
        // Act
        var bucket = ScanTelemetry.BucketOf(batchSize);

        // Assert
        Assert.Equal(expected, bucket);
    }

    public void Dispose()
    {
        _spans.Dispose();
        _meters.Dispose();
        _services.Dispose();
    }

    private static ScanUpload[] Batch(int size) =>
        [.. Enumerable.Range(0, size).Select(_ => TestData.Scan(ScanType.InTransit))];

    private static string Tag(ReadOnlySpan<KeyValuePair<string, object?>> tags, string name)
    {
        foreach (var tag in tags)
        {
            if (tag.Key == name)
            {
                return tag.Value?.ToString() ?? string.Empty;
            }
        }

        return string.Empty;
    }
}
