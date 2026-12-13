using System.Net;
using ApexPost.Api.Security;
using ApexPost.Api.Tests.Support;

namespace ApexPost.Api.Tests.Security;

/// <summary>
/// Regression tests for SECURITY-FINDINGS.md S-02 and Burp plan B-H1 to B-H5: every API answer carries nosniff,
/// X-Frame-Options, Referrer-Policy and a CSP, including ProblemDetails written by the exception handler (which
/// clears headers) and 401s from authentication. Swagger UI keeps all headers except the CSP.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ApiSecurityHeadersTests(ApiFactory factory) : IClassFixture<ApiFactory>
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
    public async Task AnyAnswer_SuccessOrProblemDetails_CarriesAllSecurityHeaders(string path, HttpStatusCode expected)
    {
        // Arrange
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync(path, Ct);

        // Assert
        Assert.Equal(expected, response.StatusCode);
        AssertBrowserHeaders(response);
        Assert.Equal(ApiSecurityHeaders.ContentSecurityPolicy, Header(response, "Content-Security-Policy"));
    }

    [Fact]
    public async Task UnauthenticatedRequest_401ProblemDetails_CarriesAllSecurityHeaders()
    {
        // Arrange
        using var client = factory.ClientWith(token: null);

        // Act
        using var response = await client.GetAsync(ApiClient.V2Shipments, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        AssertBrowserHeaders(response);
        Assert.Equal(ApiSecurityHeaders.ContentSecurityPolicy, Header(response, "Content-Security-Policy"));
    }

    [Fact]
    public async Task SwaggerUi_InDevelopment_KeepsHeadersExceptTheStrictCsp()
    {
        // Arrange
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/swagger/index.html", Ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertBrowserHeaders(response);
        Assert.False(response.Headers.Contains("Content-Security-Policy"));
    }

    private static void AssertBrowserHeaders(HttpResponseMessage response)
    {
        Assert.Equal(ApiSecurityHeaders.NoSniff, Header(response, "X-Content-Type-Options"));
        Assert.Equal(ApiSecurityHeaders.FrameOptions, Header(response, "X-Frame-Options"));
        Assert.Equal(ApiSecurityHeaders.ReferrerPolicy, Header(response, "Referrer-Policy"));
    }

    private static string Header(HttpResponseMessage response, string name) =>
        Assert.Single(response.Headers.GetValues(name));
}
