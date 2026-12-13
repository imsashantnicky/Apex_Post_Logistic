using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ApexPost.Api.Contracts.V1;
using ApexPost.Api.Security;
using ApexPost.Api.Tests.Support;

namespace ApexPost.Api.Tests.Security;

/// <summary>
/// Burp plan B-I1 to B-I4 (SECURITY-FINDINGS.md section 5): the payloads Burp Intruder sends. SQL in the city filter
/// is a plain value (no rows, no error, no delay), SQL in the tracking number never passes the route constraint, and
/// script in a JSON body is stored as text and returned as a JSON string value. ASP.NET Core writes JSON with the
/// relaxed encoder (&lt; stays &lt;), so the protection is the application/json type plus nosniff, not escaping.
/// </summary>
[Trait("Category", "Integration")]
public sealed class InjectionPayloadTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly TimeSpan WaitForDelay = TimeSpan.FromSeconds(5);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static TheoryData<string> SqlPayloads => new()
    {
        "' OR 1=1--",
        "'; WAITFOR DELAY '0:0:5'--",
    };

    [Theory]
    [MemberData(nameof(SqlPayloads))]
    public async Task ListShipments_SqlInCityFilter_IsAValueThatMatchesNothing(string payload)
    {
        // Arrange
        using var client = factory.CreateClient();
        var url = $"{ApiClient.V2Shipments}?city={Uri.EscapeDataString(payload)}";
        var started = TimeProvider.System.GetTimestamp();

        // Act
        using var response = await client.GetAsync(url, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        Assert.Equal(0, body.RootElement.GetProperty("totalCount").GetInt32());
        Assert.True(TimeProvider.System.GetElapsedTime(started) < WaitForDelay, "The WAITFOR payload was executed.");
    }

    [Theory]
    [MemberData(nameof(SqlPayloads))]
    public async Task GetShipment_SqlAsTrackingNumber_Returns404WithoutReachingTheDatabase(string payload)
    {
        // Arrange
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync($"{ApiClient.V2Shipments}/{Uri.EscapeDataString(payload)}", Ct);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("\"><img src=x onerror=alert(1)>")]
    public async Task CreateThenGet_ScriptInRecipientName_IsReturnedAsJsonDataWithNoSniff(string payload)
    {
        // Arrange
        using var client = factory.CreateClient();
        var trackingNumber = ApiClient.NewTrackingNumber();
        var request = new CreateShipmentRequest
        {
            TrackingNumber = trackingNumber,
            RecipientName = payload,
            RecipientPhone = "+44 20 7946 0101",
            RecipientAddress = "12 Quay Street",
            RecipientCity = "Harbour Point",
            WeightKg = 2.5m,
        };
        using var created = await client.PostAsJsonAsync(ApiClient.V1Shipments, request, Ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        // Act
        using var response = await client.GetAsync($"{ApiClient.V2Shipments}/{trackingNumber}", Ct);
        var raw = await response.Content.ReadAsStringAsync(Ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(raw);
        Assert.Equal(payload, body.RootElement.GetProperty("recipient").GetProperty("name").GetString());
        Assert.Equal(ApiSecurityHeaders.NoSniff, Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
    }
}
