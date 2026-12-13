using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using ApexPost.Api.Contracts.V1;
using ApexPost.Api.Security;
using ApexPost.Api.Tests.Support;
using Microsoft.IdentityModel.Tokens;

namespace ApexPost.Api.Tests.Security;

/// <summary>
/// Burp plan B-A3 and B-A4 (SECURITY-FINDINGS.md section 5): what Burp Decoder/JWT Editor produce. An unsigned token
/// (alg=none) and a courier token whose payload was edited to claim Admin are both refused with 401, before any role
/// check, so the edited role never reaches the Admin-only endpoint.
/// </summary>
[Trait("Category", "Integration")]
public sealed class TokenTamperingTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetShipments_UnsignedAlgNoneToken_Returns401()
    {
        // Arrange
        var parts = TestTokens.Create([ApiRoles.Courier, ApiRoles.Admin]).Split('.');
        var unsigned = $"{Base64UrlEncoder.Encode("""{"alg":"none","typ":"JWT"}""")}.{parts[1]}.";
        using var client = factory.ClientWith(unsigned);

        // Act
        using var response = await client.GetAsync(ApiClient.V2Shipments, Ct);

        // Assert
        var problem = await Problem.ReadAsync(response, HttpStatusCode.Unauthorized);
        Assert.Equal(BearerProblemEvents.InvalidTokenDetail, problem.Detail);
    }

    [Fact]
    public async Task PostShipment_CourierTokenWithRoleEditedToAdmin_Returns401AndCreatesNothing()
    {
        // Arrange
        var parts = TestTokens.Create([ApiRoles.Courier]).Split('.');
        var payload = JsonNode.Parse(Base64UrlEncoder.Decode(parts[1]))!.AsObject();
        payload[ApiClaims.Role] = new JsonArray(ApiRoles.Admin);
        var edited = $"{parts[0]}.{Base64UrlEncoder.Encode(payload.ToJsonString())}.{parts[2]}";
        using var tampered = factory.ClientWith(edited);
        var trackingNumber = ApiClient.NewTrackingNumber();
        var request = new CreateShipmentRequest
        {
            TrackingNumber = trackingNumber,
            RecipientName = "Ava Example",
            RecipientPhone = "+44 20 7946 0101",
            RecipientAddress = "12 Quay Street",
            RecipientCity = "Harbour Point",
            WeightKg = 2.5m,
        };

        // Act
        using var response = await tampered.PostAsJsonAsync(ApiClient.V1Shipments, request, Ct);

        // Assert
        var problem = await Problem.ReadAsync(response, HttpStatusCode.Unauthorized);
        Assert.Equal(BearerProblemEvents.InvalidTokenDetail, problem.Detail);
        using var admin = factory.ClientWith(TestTokens.Create([ApiRoles.Admin]));
        using var lookup = await admin.GetAsync($"{ApiClient.V1Shipments}/{trackingNumber}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, lookup.StatusCode);
    }

    [Fact]
    public void EditedPayload_DecodesToAdmin_SoTheTestReallyTampersTheRole()
    {
        // Arrange
        var parts = TestTokens.Create([ApiRoles.Courier]).Split('.');
        var payload = JsonNode.Parse(Base64UrlEncoder.Decode(parts[1]))!.AsObject();

        // Act
        payload[ApiClaims.Role] = new JsonArray(ApiRoles.Admin);
        var reread = JsonNode.Parse(Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(
            Base64UrlEncoder.Encode(payload.ToJsonString()))))!;

        // Assert
        Assert.Equal(ApiRoles.Admin, reread[ApiClaims.Role]![0]!.GetValue<string>());
    }
}
