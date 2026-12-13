using System.Data.Common;
using System.Globalization;
using ApexPost.Application.Tracking;
using ApexPost.Domain.Tracking;
using ApexPost.Infrastructure.Tracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace ApexPost.IntegrationTests.Tracking;

/// <summary>
/// DEBUGGING-LOG.md D-2: listing shipments with their latest scan must stay one round trip per page, whatever the
/// page size. The query projects the latest scan as a sub-query; an N+1 version (one scan query per shipment, as
/// reproduced on week6-debug-repro) sends 22 commands for this page and fails here. Runs on SQL Server, because
/// only the real provider shows how many commands EF Core sends.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ShipmentListQueryCountTests(TrackingDatabase database) : IClassFixture<TrackingDatabase>
{
    private const int Shipments = 25;
    private const int PageSize = 20;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ListAsync_PageOf20ShipmentsWithScans_SendsOneCountAndOnePageCommand()
    {
        // Arrange
        var city = "Count " + Guid.NewGuid().ToString("N")[..12];
        await CreateShipmentsWithScansAsync(city);
        var commands = new CommandCounter();
        await using var context = database.NewContext(commands);
        var queries = new SqlTrackingQueries(context);

        // Act
        var page = await queries.ListAsync(new ShipmentListFilter(1, PageSize, Status: null, City: city), Ct);

        // Assert
        Assert.Equal(Shipments, page.TotalCount);
        Assert.Equal(PageSize, page.Items.Count);
        Assert.All(page.Items, shipment => Assert.NotNull(shipment.LatestScan));
        Assert.Equal(2, commands.Count);
    }

    private async Task CreateShipmentsWithScansAsync(string city)
    {
        await using var context = database.NewContext();
        var service = new ShipmentTrackingService(
            new TrackedShipmentRepository(context),
            new SqlTrackingQueries(context),
            new TrackingUnitOfWork(context),
            Mock.Of<ICurrentCourier>(courier => courier.CourierId == TrackingTestData.CourierId),
            new FakeTimeProvider(TrackingTestData.Now),
            new ScanAgePolicy(Options.Create(new TrackingOptions())));
        var first = Random.Shared.Next(10_000_000, 89_999_000);
        for (var offset = 0; offset < Shipments; offset++)
        {
            var trackingNumber = "APX-" + (first + offset).ToString(CultureInfo.InvariantCulture);
            await service.CreateAsync(trackingNumber, TrackingTestData.Command() with { RecipientCity = city }, Ct);
            await service.UploadScansAsync(
                [
                    TrackingTestData.Scan(ScanType.Pickup, trackingNumber),
                    TrackingTestData.Scan(ScanType.InTransit, trackingNumber, minutesAfterNow: 5),
                ],
                Ct);
        }
    }

    /// <summary>Counts every SQL command the context sends (queries, scalars and writes).</summary>
    private sealed class CommandCounter : DbCommandInterceptor
    {
        public int Count { get; private set; }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Count++;
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<object> result,
            CancellationToken cancellationToken = default)
        {
            Count++;
            return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            Count++;
            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
