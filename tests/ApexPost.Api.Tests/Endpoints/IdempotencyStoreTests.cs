using ApexPost.Api.Tests.Support;
using ApexPost.Application.Tracking;
using ApexPost.Domain.Tracking;
using ApexPost.Infrastructure.Tracking;
using Microsoft.EntityFrameworkCore;

namespace ApexPost.Api.Tests.Endpoints;

/// <summary>
/// The promise that the key and the changes of its action are stored together or not at all, on a real database.
/// </summary>
[Trait("Category", "Integration")]
public sealed class IdempotencyStoreTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(499, 1)]
    [InlineData(500, 0)]
    public async Task RunOnce_ServerError_TakesBackTheChangesAndTheKey(int statusCode, int expectedRows)
    {
        // Arrange
        var request = NewRequest();
        var device = Guid.NewGuid();
        await using var database = factory.OpenTrackingDatabase();
        var store = new SqlIdempotencyStore(database, factory.Clock);

        // Act
        var response = await store.RunOnceAsync(
            request,
            token => SaveIntakeAsync(database, device, statusCode, token),
            Ct);

        // Assert
        Assert.Equal(statusCode, response.StatusCode);
        Assert.Equal((expectedRows, expectedRows), await RowsAsync(request.Key, device));
    }

    [Fact]
    public async Task RunOnce_ActionThrowsAfterSaving_LeavesNothingAndCanRunAgain()
    {
        // Arrange
        var request = NewRequest();
        var device = Guid.NewGuid();
        await using var database = factory.OpenTrackingDatabase();
        var store = new SqlIdempotencyStore(database, factory.Clock);

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.RunOnceAsync(
            request,
            async token =>
            {
                await SaveIntakeAsync(database, device, 201, token);
                throw new InvalidOperationException("The server stops here.");
            },
            Ct));
        var afterFailure = await RowsAsync(request.Key, device);
        await store.RunOnceAsync(request, token => SaveIntakeAsync(database, device, 201, token), Ct);

        // Assert
        Assert.Equal((0, 0), afterFailure);
        Assert.Equal((1, 1), await RowsAsync(request.Key, device));
    }

    [Theory]
    [InlineData("PATCH", "/api/v2/intakes")]
    [InlineData("POST", "/api/v2/shipments")]
    public async Task RunOnce_KeyOfAnotherMethodOrPath_ThrowsAndRunsNothing(string method, string path)
    {
        // Arrange
        var request = NewRequest();
        var device = Guid.NewGuid();
        await using var database = factory.OpenTrackingDatabase();
        var store = new SqlIdempotencyStore(database, factory.Clock);
        await store.RunOnceAsync(request, token => SaveIntakeAsync(database, device, 201, token), Ct);

        // Act
        await Assert.ThrowsAsync<IdempotencyKeyReusedException>(() => store.RunOnceAsync(
            request with { Method = method, Path = path },
            token => SaveIntakeAsync(database, device, 201, token),
            Ct));

        // Assert
        Assert.Equal((1, 1), await RowsAsync(request.Key, device));
    }

    private static IdempotentRequest NewRequest() =>
        new("CR-101", Guid.NewGuid().ToString(), "POST", "/api/v2/intakes", DeviceId: null);

    private static async Task<IdempotentResponse> SaveIntakeAsync(
        TrackingDbContext database,
        Guid device,
        int statusCode,
        CancellationToken cancellationToken)
    {
        var now = ApiFactory.FixedNow.UtcDateTime;
        var details = new IntakeDetails("APX-20000001", IntakeCondition.Good, null, null, null, null, now, device);
        database.Intakes.Add(ParcelIntake.Record(details, now));
        await database.SaveChangesAsync(cancellationToken);
        return new IdempotentResponse(statusCode, "application/json", null, "{}");
    }

    private async Task<(int Keys, int Intakes)> RowsAsync(string key, Guid device)
    {
        await using var database = factory.OpenTrackingDatabase();
        return (
            await database.IdempotencyKeys.CountAsync(record => record.Key == key, Ct),
            await database.Intakes.CountAsync(intake => intake.DeviceId == device, Ct));
    }
}
