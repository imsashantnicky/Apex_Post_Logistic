using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using ApexPost.Api.Security;
using ApexPost.Api.Tests.Support;
using ApexPost.Domain.Tracking;
using Microsoft.EntityFrameworkCore;
using static ApexPost.Api.Tests.Support.ApiClient;

namespace ApexPost.Api.Tests.Endpoints;

/// <summary>POST /api/v2/intakes and its alias /api/intakes: what is stored, and what is refused with 400.</summary>
[Trait("Category", "Integration")]
public sealed class IntakeEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string V2Intakes = "/api/v2/intakes";
    private const string Seeded = "APX-20000001";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(V2Intakes)]
    [InlineData("/api/intakes")]
    public async Task Create_ValidIntake_Returns201AndStoresEveryField(string route)
    {
        // Arrange
        using var client = factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(route, ValidIntake(), Ct);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
        await using var database = factory.OpenTrackingDatabase();
        var stored = await database.Intakes.AsNoTracking().SingleAsync(intake => intake.Id == id, Ct);
        Assert.Equal(Seeded, stored.TrackingNumber);
        Assert.Equal(IntakeCondition.Damaged, stored.Condition);
        Assert.Equal("One corner is dented.", stored.Notes);
        Assert.Equal(51.5072, stored.Latitude);
        Assert.Equal(-0.1276, stored.Longitude);
        Assert.Equal(12.5, stored.AccuracyMetres);
        Assert.Equal(ApiFactory.FixedNow.UtcDateTime.AddHours(-3), stored.CapturedAtUtc);
        Assert.Equal(Guid.Parse("3f2504e0-4f89-41d3-9a0c-0305e82c3301"), stored.DeviceId);
        Assert.True(stored.CreatedAtUtc > stored.CapturedAtUtc);
    }

    [Fact]
    public async Task Create_WithoutNotesAndLocation_Returns201()
    {
        // Arrange
        using var client = factory.CreateClient();
        var body = ValidIntake();
        foreach (var optional in new[] { "notes", "latitude", "longitude", "accuracyMetres" })
        {
            body.Remove(optional);
        }

        // Act
        var response = await client.PostAsJsonAsync(V2Intakes, body, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    public static TheoryData<string, string?, string> InvalidFields => new()
    {
        { "trackingNumber", "\"APX-1\"", "TrackingNumber" },
        { "trackingNumber", "\"APX-29999999\"", "trackingNumber" },
        { "condition", null, "Condition" },
        { "condition", "9", "Condition" },
        { "latitude", "90.1", "Latitude" },
        { "longitude", "-180.1", "Longitude" },
        { "longitude", null, "Longitude" },
        { "accuracyMetres", "-1", "AccuracyMetres" },
        { "capturedAtUtc", null, "CapturedAtUtc" },
        { "capturedAtUtc", "\"2099-01-01T00:00:00Z\"", "CapturedAtUtc" },
        { "deviceId", null, "DeviceId" },
        { "deviceId", "\"00000000-0000-0000-0000-000000000000\"", "DeviceId" },
    };

    [Theory]
    [MemberData(nameof(InvalidFields))]
    public async Task Create_InvalidField_Returns400NamingTheField(string field, string? json, string errorKey)
    {
        // Arrange
        using var client = factory.CreateClient();
        var body = ValidIntake();
        body[field] = json is null ? null : JsonNode.Parse(json);

        // Act
        var response = await client.PostAsJsonAsync(V2Intakes, body, Ct);

        // Assert
        var problem = await Problem.ReadAsync(response, HttpStatusCode.BadRequest);
        Assert.True(problem.Root.GetProperty("errors").TryGetProperty(errorKey, out _), problem.Root.ToString());
    }

    [Theory]
    [InlineData(ParcelIntake.NotesLength, HttpStatusCode.Created)]
    [InlineData(ParcelIntake.NotesLength + 1, HttpStatusCode.BadRequest)]
    public async Task Create_NotesLength_IsLimited(int length, HttpStatusCode expected)
    {
        // Arrange
        using var client = factory.CreateClient();
        var body = ValidIntake();
        body["notes"] = new string('x', length);

        // Act
        var response = await client.PostAsJsonAsync(V2Intakes, body, Ct);

        // Assert
        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData(V2Intakes)]
    [InlineData("/api/intakes")]
    public async Task Create_WithoutToken_Returns401(string route)
    {
        // Arrange
        using var client = factory.ClientWith(null);

        // Act
        var response = await client.PostAsJsonAsync(route, ValidIntake(), Ct);

        // Assert
        await Problem.ReadAsync(response, HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(ApiRoles.Admin, HttpStatusCode.Created)]
    [InlineData(ApiRoles.Courier, HttpStatusCode.Created)]
    [InlineData("Visitor", HttpStatusCode.Forbidden)]
    public async Task Create_Role_DecidesAccess(string role, HttpStatusCode expected)
    {
        // Arrange
        using var client = factory.ClientWith(TestTokens.Create([role]));

        // Act
        var response = await client.PostAsJsonAsync(V2Intakes, ValidIntake(), Ct);

        // Assert
        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Create_OnV1_Returns404Or400BecauseV1HasNoIntakes()
    {
        // Arrange
        using var client = factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/intakes", ValidIntake(), Ct);

        // Assert
        Assert.Contains(response.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.BadRequest });
    }

    private static JsonObject ValidIntake() => new()
    {
        ["trackingNumber"] = Seeded,
        ["condition"] = "Damaged",
        ["notes"] = "One corner is dented.",
        ["latitude"] = 51.5072,
        ["longitude"] = -0.1276,
        ["accuracyMetres"] = 12.5,
        ["capturedAtUtc"] = ApiFactory.FixedNow.UtcDateTime.AddHours(-3),
        ["deviceId"] = "3f2504e0-4f89-41d3-9a0c-0305e82c3301",
    };
}
