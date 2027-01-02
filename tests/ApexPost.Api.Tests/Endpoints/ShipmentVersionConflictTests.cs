using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ApexPost.Api.Errors;
using ApexPost.Api.Tests.Support;
using ApexPost.Domain.Tracking;
using static ApexPost.Api.Tests.Support.ApiClient;

namespace ApexPost.Api.Tests.Endpoints;

/// <summary>
/// The optional version in the body of PUT and PATCH status (v2): a change based on an old version is refused with 409
/// and the shipment the server has; without a version nothing changes for older clients.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ShipmentVersionConflictTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task UpdateStatus_CurrentVersion_ChangesTheShipment()
    {
        // Arrange
        using var client = factory.CreateClient();
        var trackingNumber = await CreateShipmentAsync(client, Ct);

        // Act
        var response = await PatchAsync(client, trackingNumber, new { status = "PickedUp", version = 1 });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal(2, body.GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task UpdateStatus_OldVersion_Returns409WithTheCurrentShipmentAndChangesNothing()
    {
        // Arrange
        using var client = factory.CreateClient();
        var trackingNumber = await CreateShipmentAsync(client, Ct);
        await MoveAsync(client, trackingNumber, ShipmentStatus.PickedUp, Ct);

        // Act: InTransit would be a valid move, so only the version can be the reason for the refusal.
        var response = await PatchAsync(client, trackingNumber, new { status = "InTransit", version = 1 });

        // Assert
        var problem = await Problem.ReadAsync(response, HttpStatusCode.Conflict);
        AssertCurrent(problem, version: 2, status: "PickedUp");
        Assert.Equal("PickedUp", await StatusOfAsync(client, trackingNumber));
    }

    [Fact]
    public async Task UpdateStatus_WithoutVersion_StillChangesTheShipment()
    {
        // Arrange
        using var client = factory.CreateClient();
        var trackingNumber = await CreateShipmentAsync(client, Ct);
        await MoveAsync(client, trackingNumber, ShipmentStatus.PickedUp, Ct);

        // Act
        var response = await PatchAsync(client, trackingNumber, new { status = "InTransit" });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UpdateStatus_BackwardMove_Returns409WithoutTheCurrentShipment()
    {
        // Arrange
        using var client = factory.CreateClient();
        var trackingNumber = await CreateShipmentAsync(client, Ct);

        // Act
        var response = await PatchAsync(client, trackingNumber, new { status = "Created", version = 1 });

        // Assert: a client tells the two kinds of 409 apart by this field.
        var problem = await Problem.ReadAsync(response, HttpStatusCode.Conflict);
        Assert.False(problem.Has(ApiExceptionHandler.CurrentVersionKey));
    }

    [Fact]
    public async Task UpdateStatus_VersionZero_Returns400()
    {
        // Arrange
        using var client = factory.CreateClient();
        var trackingNumber = await CreateShipmentAsync(client, Ct);

        // Act
        var response = await PatchAsync(client, trackingNumber, new { status = "PickedUp", version = 0 });

        // Assert
        await Problem.ReadAsync(response, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(1, HttpStatusCode.Conflict)]
    [InlineData(2, HttpStatusCode.OK)]
    public async Task Replace_Version_IsComparedWithTheServer(int version, HttpStatusCode expected)
    {
        // Arrange
        using var client = factory.CreateClient();
        var trackingNumber = await CreateShipmentAsync(client, Ct);
        await MoveAsync(client, trackingNumber, ShipmentStatus.PickedUp, Ct);
        var recipient = new
        {
            name = "Lee Example",
            phone = "+44 20 7946 0198",
            address = "9 Example Road",
            city = "Westfield",
        };

        // Act
        var response = await client.PutAsJsonAsync(
            $"{V2Shipments}/{trackingNumber}",
            new { recipient, weightKg = 3m, version },
            Ct);

        // Assert
        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.Conflict)
        {
            AssertCurrent(await Problem.ReadAsync(response, expected), version: 2, status: "PickedUp");
        }
    }

    [Fact]
    public async Task UpdateStatus_TwoParallelChangesOfTheSameVersion_OnlyOneWins()
    {
        // Arrange
        using var client = factory.CreateClient();
        var trackingNumber = await CreateShipmentAsync(client, Ct);

        // Act
        var responses = await Task.WhenAll(
            PatchAsync(client, trackingNumber, new { status = "PickedUp", version = 1 }),
            PatchAsync(client, trackingNumber, new { status = "InTransit", version = 1 }));

        // Assert
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        var refused = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        var problem = await Problem.ReadAsync(refused, HttpStatusCode.Conflict);
        Assert.Equal(2, problem.Root.GetProperty(ApiExceptionHandler.CurrentVersionKey).GetInt32());
    }

    private static Task<HttpResponseMessage> PatchAsync(HttpClient client, string trackingNumber, object body) =>
        client.PatchAsJsonAsync($"{V2Shipments}/{trackingNumber}/status", body, Ct);

    private static async Task<string?> StatusOfAsync(HttpClient client, string trackingNumber) =>
        (await client.GetFromJsonAsync<JsonElement>($"{V2Shipments}/{trackingNumber}", Ct))
            .GetProperty("status").GetString();

    private static void AssertCurrent(Problem problem, int version, string status)
    {
        Assert.Equal(version, problem.Root.GetProperty(ApiExceptionHandler.CurrentVersionKey).GetInt32());
        var current = problem.Root.GetProperty(ApiExceptionHandler.CurrentShipmentKey);
        Assert.Equal(version, current.GetProperty("version").GetInt32());
        Assert.Equal(status, current.GetProperty("status").GetString());
    }
}
