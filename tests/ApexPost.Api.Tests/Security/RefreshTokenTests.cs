using System.Net;
using System.Net.Http.Json;
using ApexPost.Api.Controllers;
using ApexPost.Api.Security;
using ApexPost.Api.Tests.Support;

namespace ApexPost.Api.Tests.Security;

/// <summary>
/// POST /dev/refresh-token: a branch counter stays signed in without sending the password again. Fewer than five
/// password sign-ins run against this fixture, so the sign-in limit never interferes.
/// </summary>
[Trait("Category", "Integration")]
public sealed class RefreshTokenTests(ApiFactory factory, ProductionApiFactory production)
    : IClassFixture<ApiFactory>, IClassFixture<ProductionApiFactory>
{
    private const string Route = "/" + RefreshTokenController.Route;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SignIn_WithoutAskingForARefreshToken_AnswersAsBefore()
    {
        // Arrange
        using var anonymous = factory.ClientWith(token: null);

        // Act
        using var response = await anonymous.PostAsJsonAsync(
            "/" + AdminTokenController.Route,
            new { username = TestAdmin.Username, password = TestAdmin.Password },
            Ct);

        // Assert
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("refreshToken", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Refresh_ValidToken_ReturnsAWorkingAccessTokenAndANewRefreshToken()
    {
        // Arrange
        using var anonymous = factory.ClientWith(token: null);
        var signedIn = await SignInAsync(anonymous);

        // Act
        using var response = await RefreshAsync(anonymous, signedIn.RefreshToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var renewed = (await response.Content.ReadFromJsonAsync<AdminTokenResponse>(Ct))!;
        Assert.Equal(TestAdmin.Username, renewed.Username);
        Assert.NotEqual(signedIn.RefreshToken, renewed.RefreshToken);
        Assert.Equal(signedIn.RefreshTokenExpiresAtUtc, renewed.RefreshTokenExpiresAtUtc);
        using var admin = factory.ClientWith(renewed.AccessToken);
        using var list = await admin.GetAsync(ApiClient.V2Shipments, Ct);
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
    }

    [Fact]
    public async Task Revoke_ValidToken_MakesTheNextRefreshAnswer401()
    {
        // Arrange
        using var anonymous = factory.ClientWith(token: null);
        var signedIn = await SignInAsync(anonymous);

        // Act
        using var revoked = await anonymous.PostAsJsonAsync(
            Route + "/revoke",
            new { refreshToken = signedIn.RefreshToken },
            Ct);
        using var response = await RefreshAsync(anonymous, signedIn.RefreshToken);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);
        var problem = await Problem.ReadAsync(response, HttpStatusCode.Unauthorized);
        Assert.Equal(RefreshTokenController.InvalidTokenDetail, problem.Detail);
    }

    [Theory]
    [InlineData("not-a-token-of-this-api", HttpStatusCode.Unauthorized)]
    [InlineData(null, HttpStatusCode.BadRequest)]
    public async Task Refresh_UnknownOrMissingToken_IsRefusedWithoutRepeatingIt(string? token, HttpStatusCode expected)
    {
        // Arrange
        using var anonymous = factory.ClientWith(token: null);

        // Act
        using var response = await RefreshAsync(anonymous, token);

        // Assert
        Assert.Equal(expected, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("not-a-token-of-this-api", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Route)]
    [InlineData(Route + "/revoke")]
    public async Task Endpoints_OutsideDevelopment_Return404(string route)
    {
        // Arrange
        using var anonymous = production.ClientWith(token: null);

        // Act
        using var response = await anonymous.PostAsJsonAsync(route, new { refreshToken = "any" }, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient client, string? refreshToken) =>
        client.PostAsJsonAsync(Route, new { refreshToken }, Ct);

    private static async Task<AdminTokenResponse> SignInAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            "/" + AdminTokenController.Route,
            new { username = TestAdmin.Username, password = TestAdmin.Password, includeRefreshToken = true },
            Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AdminTokenResponse>(Ct))!;
    }
}
