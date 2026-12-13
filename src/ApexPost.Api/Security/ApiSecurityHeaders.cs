using ApexPost.Api.OpenApi;

namespace ApexPost.Api.Security;

/// <summary>
/// Adds the browser protection headers to every API response. The API returns text that users typed (recipient
/// names, addresses, scan notes) and echoes rule messages in ProblemDetails, so no browser may sniff a body as HTML
/// (<c>nosniff</c>, SECURITY-FINDINGS.md S-02), render it in a frame, run anything from it (CSP) or leak the URL
/// (Referrer-Policy). Same intent as the Web app's SecurityHeadersMiddleware, with a stricter CSP because the API
/// serves no pages (Burp plan B-H1 to B-H5).
/// </summary>
public static class ApiSecurityHeaders
{
    /// <summary>The X-Content-Type-Options value.</summary>
    public const string NoSniff = "nosniff";

    /// <summary>The X-Frame-Options value.</summary>
    public const string FrameOptions = "DENY";

    /// <summary>The Referrer-Policy value.</summary>
    public const string ReferrerPolicy = "no-referrer";

    /// <summary>The Content-Security-Policy value: a JSON API loads nothing and may not be framed.</summary>
    public const string ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";

    /// <summary>
    /// Sets the headers when the response starts, so they survive <c>UseExceptionHandler</c>, which clears the
    /// headers before it writes a ProblemDetails body. Register it first in the pipeline. Swagger UI (Development
    /// only) is an HTML page with its own scripts, so it keeps every header except the CSP.
    /// </summary>
    /// <param name="app">The application pipeline.</param>
    /// <returns>The same pipeline.</returns>
    public static IApplicationBuilder UseApiSecurityHeaders(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.XContentTypeOptions = NoSniff;
                headers.XFrameOptions = FrameOptions;
                headers["Referrer-Policy"] = ReferrerPolicy;
                if (!context.Request.Path.StartsWithSegments("/" + ApiDocumentation.SwaggerUiPrefix))
                {
                    headers.ContentSecurityPolicy = ContentSecurityPolicy;
                }

                return Task.CompletedTask;
            });
            return next(context);
        });
}
