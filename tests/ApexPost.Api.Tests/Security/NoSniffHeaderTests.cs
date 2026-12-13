using System.Net;
using ApexPost.Api.Security;
using ApexPost.Api.Tests.Support;

namespace ApexPost.Api.Tests.Security;

/// <summary>
/// Regression tests for SECURITY-FINDINGS.md S-02: every API answer carries <c>X-Content-Type-Options: nosniff</c>,
/// including ProblemDetails written by the exception handler (which clears headers) and 401s from authentication.
/// </summary>
[Trait("Category", "Integration")]
public sealed class NoSniffHeaderTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static TheoryData<string, HttpStatusCode> Answers => new()
    {
        { ApiClient.V2Shipments, HttpStatusCode.OK },
        { "/test/throw/domain", HttpStatusCode.BadRequest },
        { "/test/throw/unexpected", HttpStatusCode.InternalServerError },
        { "/api/v2/no-such-route", HttpStatusCode.NotFound },
    };

    [Theory]
    [MemberData(nameof(Answers))]
    public async Task AnyAnswer_SuccessOrProblemDetails_CarriesNoSniff(string path, HttpStatusCode expected)
    {
        // Arrange
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync(path, Ct);

        // Assert
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(NoSniffHeader.Value, Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
    }

    [Fact]
    public async Task UnauthenticatedRequest_401ProblemDetails_CarriesNoSniff()
    {
        // Arrange
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = null;

        // Act
        using var response = await client.GetAsync(ApiClient.V2Shipments, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(NoSniffHeader.Value, Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
    }
}
