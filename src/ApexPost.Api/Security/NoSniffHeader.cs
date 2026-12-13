namespace ApexPost.Api.Security;

/// <summary>
/// Adds <c>X-Content-Type-Options: nosniff</c> to every API response. The API returns text that users typed
/// (recipient names, addresses, scan notes) and echoes rule messages in ProblemDetails; with nosniff a browser never
/// guesses that such a JSON body is HTML or script, so stored text cannot run as markup (SECURITY-FINDINGS.md S-02).
/// </summary>
public static class NoSniffHeader
{
    /// <summary>The header value.</summary>
    public const string Value = "nosniff";

    /// <summary>
    /// Sets the header when the response starts, so it survives <c>UseExceptionHandler</c>, which clears the
    /// headers before it writes a ProblemDetails body. Register it first in the pipeline.
    /// </summary>
    /// <param name="app">The application pipeline.</param>
    /// <returns>The same pipeline.</returns>
    public static IApplicationBuilder UseNoSniffHeader(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                context.Response.Headers.XContentTypeOptions = Value;
                return Task.CompletedTask;
            });
            return next(context);
        });
}
