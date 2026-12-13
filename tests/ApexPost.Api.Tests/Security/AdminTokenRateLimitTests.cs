using System.Net;
using System.Net.Http.Json;
using ApexPost.Api.Composition;
using ApexPost.Api.Controllers;
using ApexPost.Api.Tests.Support;

namespace ApexPost.Api.Tests.Security;

/// <summary>
/// POST /dev/admin-token allows <see cref="ApiSecurityRegistration.AdminLoginPermitLimit"/> attempts per client
/// address and minute; the next one gets 429 ProblemDetails with Retry-After, even with the right password.
/// Outside Development the route does not exist. Each fixture is its own host, so its limiter starts empty.
/// </summary>
[Trait("Category", "Integration")]
public sealed class AdminTokenRateLimitTests(ApiFactory development, ProductionApiFactory production)
    : IClassFixture<ApiFactory>, IClassFixture<ProductionApiFactory>
{
    private const string Route = "/" + AdminTokenController.Route;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Issue_MoreAttemptsThanTheLimit_Returns429WithRetryAfter()
    {
        // Arrange
        using var anonymous = development.ClientWith(token: null);
        var wrong = new { username = TestAdmin.Username, password = "Wrong-password-for-tests" };
        for (var attempt = 0; attempt < ApiSecurityRegistration.AdminLoginPermitLimit; attempt++)
        {
            using var refused = await anonymous.PostAsJsonAsync(Route, wrong, Ct);
            Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
        }

        // Act
        using var response = await anonymous.PostAsJsonAsync(
            Route,
            new { username = TestAdmin.Username, password = TestAdmin.Password },
            Ct);

        // Assert
        var problem = await Problem.ReadAsync(response, HttpStatusCode.TooManyRequests);
        Assert.Equal("Too many requests", problem.Title);
        Assert.NotNull(response.Headers.RetryAfter);
    }

    [Fact]
    public async Task Issue_OutsideDevelopment_Returns404()
    {
        // Arrange
        using var anonymous = production.ClientWith(token: null);

        // Act
        using var response = await anonymous.PostAsJsonAsync(
            Route,
            new { username = TestAdmin.Username, password = TestAdmin.Password },
            Ct);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
