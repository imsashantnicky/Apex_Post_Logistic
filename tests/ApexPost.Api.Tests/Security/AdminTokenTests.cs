using System.Net;
using System.Net.Http.Json;
using ApexPost.Api.Contracts.V1;
using ApexPost.Api.Controllers;
using ApexPost.Api.Security;
using ApexPost.Api.Tests.Support;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ApexPost.Api.Tests.Security;

/// <summary>
/// POST /dev/admin-token: the Admin panel's Development sign-in. The account comes from configuration
/// (<see cref="TestAdmin"/>, user-secrets in real use); a match gives a 30-minute Admin token signed like every other
/// token, and a wrong user name or password gives the same generic 401. Fewer than five sign-ins run against this
/// fixture, so the rate limit (<see cref="AdminTokenRateLimitTests"/>) never interferes.
/// </summary>
[Trait("Category", "Integration")]
public sealed class AdminTokenTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Route = "/" + AdminTokenController.Route;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Issue_ValidCredentials_ReturnsAdminTokenValidFor30Minutes()
    {
        // Arrange
        using var anonymous = factory.ClientWith(token: null);
        var now = factory.Clock.GetUtcNow().UtcDateTime;

        // Act
        using var response = await anonymous.PostAsJsonAsync(
            Route,
            new { username = TestAdmin.Username, password = TestAdmin.Password },
            Ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<AdminTokenResponse>(Ct))!;
        Assert.Equal(("Bearer", TestAdmin.Username), (body.TokenType, body.Username));
        Assert.InRange(body.ExpiresAtUtc, now.AddMinutes(30), factory.Clock.GetUtcNow().UtcDateTime.AddMinutes(30));
        var jwt = new JsonWebToken(body.AccessToken);
        Assert.Equal(TestTokens.Issuer, jwt.Issuer);
        Assert.Contains(TestTokens.Audience, jwt.Audiences);
        Assert.Equal(ApiRoles.Admin, jwt.GetClaim(ApiClaims.Role).Value);
        Assert.Equal(TestAdmin.Username, jwt.Subject);
        Assert.False(jwt.TryGetClaim(ApiClaims.CourierId, out _));
    }

    [Theory]
    [InlineData(TestAdmin.Username, "Wrong-password-for-tests")]
    [InlineData("someone.else", TestAdmin.Password)]
    public async Task Issue_WrongPasswordOrUnknownUser_Returns401WithOneGenericMessage(string username, string password)
    {
        // Arrange
        using var anonymous = factory.ClientWith(token: null);

        // Act
        using var response = await anonymous.PostAsJsonAsync(Route, new { username, password }, Ct);

        // Assert
        var problem = await Problem.ReadAsync(response, HttpStatusCode.Unauthorized);
        Assert.Equal(AdminTokenController.InvalidCredentialsDetail, problem.Detail);
        Assert.DoesNotContain(password, await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AdminToken_OnAdminOnlyEndpoints_CreatesAndDeletesAShipment()
    {
        // Arrange
        using var anonymous = factory.ClientWith(token: null);
        using var signIn = await anonymous.PostAsJsonAsync(
            Route,
            new { username = TestAdmin.Username, password = TestAdmin.Password },
            Ct);
        var token = (await signIn.Content.ReadFromJsonAsync<AdminTokenResponse>(Ct))!.AccessToken;
        using var admin = factory.ClientWith(token);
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
        using var created = await admin.PostAsJsonAsync(ApiClient.V1Shipments, request, Ct);
        using var deleted = await admin.DeleteAsync($"{ApiClient.V2Shipments}/{trackingNumber}", Ct);

        // Assert
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact]
    public async Task Issue_MissingPassword_Returns400WithoutSigningIn()
    {
        // Arrange
        using var anonymous = factory.ClientWith(token: null);

        // Act
        using var response = await anonymous.PostAsJsonAsync(Route, new { username = TestAdmin.Username }, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
