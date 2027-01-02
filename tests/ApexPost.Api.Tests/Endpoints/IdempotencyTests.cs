using System.Net;
using System.Net.Http.Json;
using ApexPost.Api.Idempotency;
using ApexPost.Api.Security;
using ApexPost.Api.Tests.Support;
using ApexPost.Domain.Tracking;
using ApexPost.Infrastructure.Tracking;
using Microsoft.EntityFrameworkCore;
using static ApexPost.Api.Tests.Support.ApiClient;

namespace ApexPost.Api.Tests.Endpoints;

/// <summary>The Idempotency-Key header through the whole pipeline, checked against the rows in the database.</summary>
[Trait("Category", "Integration")]
public sealed class IdempotencyTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Intakes = "/api/v2/intakes";
    private const int ParallelRequests = 5;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Post_SameKeyTwice_RunsOnceAndRepeatsTheAnswerUnchanged()
    {
        // Arrange
        using var client = factory.CreateClient();
        var key = NewKey();
        var trackingNumber = NewTrackingNumber();

        // Act: without the key, the second create would be refused with 409.
        var first = await SendAsync(client, HttpMethod.Post, V2Shipments, key, Shipment(trackingNumber));
        var second = await SendAsync(client, HttpMethod.Post, V2Shipments, key, Shipment(trackingNumber));

        // Assert
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        await AssertSameAnswerAsync(first, second);
        Assert.NotNull(second.Headers.Location);
    }

    [Fact]
    public async Task Patch_SameKeyTwice_ChangesTheShipmentOnce()
    {
        // Arrange
        using var client = factory.CreateClient();
        var trackingNumber = await CreateShipmentAsync(client, Ct);
        var route = $"{V2Shipments}/{trackingNumber}/status";
        var key = NewKey();

        // Act
        var first = await SendAsync(client, HttpMethod.Patch, route, key, new { status = "PickedUp", version = 1 });
        var second = await SendAsync(client, HttpMethod.Patch, route, key, new { status = "PickedUp", version = 1 });

        // Assert
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        await AssertSameAnswerAsync(first, second);
        await using var database = factory.OpenTrackingDatabase();
        var stored = await database.Shipments.AsNoTracking()
            .SingleAsync(shipment => shipment.TrackingNumber == trackingNumber, Ct);
        Assert.Equal(2, stored.Version);
    }

    [Fact]
    public async Task Post_WithoutKey_RunsEveryTime()
    {
        // Arrange
        using var client = factory.CreateClient();
        var device = Guid.NewGuid();

        // Act
        await client.PostAsJsonAsync(Intakes, Intake(device), Ct);
        await client.PostAsJsonAsync(Intakes, Intake(device), Ct);

        // Assert
        Assert.Equal(2, await IntakesOfAsync(device));
    }

    [Fact]
    public async Task Post_SameKeyInParallel_StoresOneRowAndGivesEveryoneTheSameAnswer()
    {
        // Arrange
        using var client = factory.CreateClient();
        var device = Guid.NewGuid();
        var key = NewKey();

        // Act
        var responses = await Task.WhenAll(Enumerable.Range(0, ParallelRequests)
            .Select(_ => SendAsync(client, HttpMethod.Post, Intakes, key, Intake(device))));

        // Assert
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
        var bodies = await Task.WhenAll(responses.Select(response => response.Content.ReadAsStringAsync(Ct)));
        Assert.Single(bodies.Distinct());
        Assert.Equal(1, await IntakesOfAsync(device));
    }

    [Theory]
    [InlineData("/api/v2/shipments")]
    [InlineData("/api/intakes")]
    public async Task Post_KeyUsedForAnotherPath_Returns422AndRunsNothing(string otherPath)
    {
        // Arrange
        using var client = factory.CreateClient();
        var key = NewKey();
        var device = Guid.NewGuid();
        await SendAsync(client, HttpMethod.Post, Intakes, key, Intake(device));

        // Act
        var response = await SendAsync(client, HttpMethod.Post, otherPath, key, Intake(device));

        // Assert
        await Problem.ReadAsync(response, HttpStatusCode.UnprocessableEntity);
        Assert.Equal(1, await IntakesOfAsync(device));
    }

    [Fact]
    public async Task Patch_ConflictAnswer_IsKeptEvenWhenTheConflictIsGone()
    {
        // Arrange
        using var client = factory.CreateClient();
        var trackingNumber = await CreateShipmentAsync(client, Ct);
        var route = $"{V2Shipments}/{trackingNumber}/status";
        var key = NewKey();
        var body = new { status = "PickedUp", version = 2 };
        var first = await SendAsync(client, HttpMethod.Patch, route, key, body);
        await client.PutAsJsonAsync($"{V2Shipments}/{trackingNumber}", Shipment(trackingNumber), Ct);

        // Act: version 2 is right by now, but this key already has its answer. A new key may try again.
        var repeated = await SendAsync(client, HttpMethod.Patch, route, key, body);
        var withNewKey = await SendAsync(client, HttpMethod.Patch, route, NewKey(), body);

        // Assert
        await Problem.ReadAsync(first, HttpStatusCode.Conflict);
        await AssertSameAnswerAsync(first, repeated);
        Assert.Equal(HttpStatusCode.OK, withNewKey.StatusCode);
    }

    [Fact]
    public async Task Post_ValidationError_IsKeptAsProblemDetails()
    {
        // Arrange
        using var client = factory.CreateClient();
        var key = NewKey();

        // Act
        var first = await SendAsync(client, HttpMethod.Post, Intakes, key, new { condition = "Good" });
        var second = await SendAsync(client, HttpMethod.Post, Intakes, key, new { condition = "Good" });

        // Assert
        await Problem.ReadAsync(second, HttpStatusCode.BadRequest);
        await AssertSameAnswerAsync(first, second);
    }

    [Fact]
    public async Task Post_SameKeyOfAnotherUser_IsAnotherKey()
    {
        // Arrange
        using var first = factory.ClientWith(TestTokens.Create([ApiRoles.Courier]));
        using var second = factory.ClientWith(TestTokens.Create([ApiRoles.Courier], TestTokens.OtherCourier));
        var key = NewKey();
        var device = Guid.NewGuid();

        // Act
        await SendAsync(first, HttpMethod.Post, Intakes, key, Intake(device));
        await SendAsync(second, HttpMethod.Post, Intakes, key, Intake(device));

        // Assert
        Assert.Equal(2, await IntakesOfAsync(device));
    }

    [Fact]
    public async Task Post_WithKey_StoresMethodPathStatusAndDevice()
    {
        // Arrange
        using var client = factory.CreateClient();
        var key = NewKey();
        var device = Guid.NewGuid();

        // Act
        await SendAsync(client, HttpMethod.Post, Intakes, key, Intake(device), device.ToString());

        // Assert
        var stored = Assert.Single(await KeysAsync(key));
        Assert.Equal("POST", stored.Method);
        Assert.Equal(Intakes, stored.Path);
        Assert.Equal(201, stored.StatusCode);
        Assert.Equal(device.ToString(), stored.DeviceId);
        Assert.Equal(TestTokens.Courier, stored.Owner);
        Assert.Contains(device.ToString(), stored.ResponseBody, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(IdempotencyMiddleware.MaximumLength, HttpStatusCode.Created)]
    [InlineData(IdempotencyMiddleware.MaximumLength + 1, HttpStatusCode.BadRequest)]
    public async Task Post_KeyLength_IsLimited(int length, HttpStatusCode expected)
    {
        // Arrange
        using var client = factory.CreateClient();
        var key = NewKey().PadRight(length, 'x');

        // Act
        var response = await SendAsync(client, HttpMethod.Post, Intakes, key, Intake(Guid.NewGuid()));

        // Assert
        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Post_RefusedCallerOrSignIn_StoresNoKey()
    {
        // Arrange
        using var anonymous = factory.ClientWith(null);
        using var visitor = factory.ClientWith(TestTokens.Create(["Visitor"]));
        using var client = factory.CreateClient();
        var key = NewKey();

        // Act
        var unauthorized = await SendAsync(anonymous, HttpMethod.Post, Intakes, key, Intake(Guid.NewGuid()));
        var forbidden = await SendAsync(visitor, HttpMethod.Post, Intakes, key, Intake(Guid.NewGuid()));
        var signIn = await SendAsync(client, HttpMethod.Post, "/dev/token", key, new { courierId = "CR-101" });

        // Assert: above all, no access token may end up in the table.
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);
        Assert.Empty(await KeysAsync(key));
    }

    private static string NewKey() => Guid.NewGuid().ToString();

    private static object Intake(Guid device) => new
    {
        trackingNumber = "APX-20000001",
        condition = "Good",
        capturedAtUtc = ApiFactory.FixedNow.UtcDateTime.AddHours(-1),
        deviceId = device,
    };

    private static object Shipment(string trackingNumber) => new
    {
        trackingNumber,
        recipient = new
        {
            name = "Lee Example",
            phone = "+44 20 7946 0198",
            address = "9 Example Road",
            city = "Westfield",
        },
        weightKg = 1m,
    };

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        string route,
        string key,
        object body,
        string? device = null)
    {
        using var request = new HttpRequestMessage(method, route) { Content = JsonContent.Create(body) };
        request.Headers.Add(IdempotencyMiddleware.KeyHeader, key);
        if (device is not null)
        {
            request.Headers.Add(IdempotencyMiddleware.DeviceHeader, device);
        }

        return await client.SendAsync(request, Ct);
    }

    private static async Task AssertSameAnswerAsync(HttpResponseMessage first, HttpResponseMessage second)
    {
        Assert.Equal(first.StatusCode, second.StatusCode);
        Assert.Equal(first.Content.Headers.ContentType, second.Content.Headers.ContentType);
        Assert.Equal(first.Headers.Location, second.Headers.Location);
        Assert.Equal(await first.Content.ReadAsStringAsync(Ct), await second.Content.ReadAsStringAsync(Ct));
    }

    private async Task<int> IntakesOfAsync(Guid device)
    {
        await using var database = factory.OpenTrackingDatabase();
        return await database.Intakes.CountAsync(intake => intake.DeviceId == device, Ct);
    }

    private async Task<List<IdempotencyKeyRecord>> KeysAsync(string key)
    {
        await using var database = factory.OpenTrackingDatabase();
        return await database.IdempotencyKeys.AsNoTracking().Where(record => record.Key == key).ToListAsync(Ct);
    }
}
