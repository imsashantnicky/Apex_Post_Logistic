using System.Text;
using ApexPost.Api.Security;
using ApexPost.Application.Exceptions;
using ApexPost.Application.Tracking;
using Microsoft.AspNetCore.Http.Features;

namespace ApexPost.Api.Idempotency;

/// <summary>
/// Makes a POST or PATCH with an <c>Idempotency-Key</c> header safe to send again: the action runs once, and every
/// repeat gets the first answer. It runs after authorization, because a key belongs to a signed-in user and a refused
/// caller must not use one up. It covers only /api, so a token from /dev/token is never stored.
/// </summary>
public sealed class IdempotencyMiddleware(RequestDelegate next)
{
    /// <summary>The request header with the key.</summary>
    public const string KeyHeader = "Idempotency-Key";

    /// <summary>The optional request header that names the device; it is stored with the key.</summary>
    public const string DeviceHeader = "X-Device-Id";

    /// <summary>The longest key and device id, the width of their columns.</summary>
    public const int MaximumLength = 64;

    private static readonly PathString ApiPath = "/api";

    /// <summary>Runs the rest of the pipeline once per key, or answers with the stored response.</summary>
    public async Task InvokeAsync(HttpContext context, IIdempotencyStore store)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(store);
        if (!Applies(context) || context.User.FindFirst(ApiClaims.Subject)?.Value is not { Length: > 0 } owner)
        {
            await next(context);
            return;
        }

        var request = new IdempotentRequest(
            owner,
            ReadHeader(context, KeyHeader),
            context.Request.Method,
            context.Request.Path.ToString(),
            context.Request.Headers.ContainsKey(DeviceHeader) ? ReadHeader(context, DeviceHeader) : null);

        context.Request.EnableBuffering();
        var endpoint = context.GetEndpoint();
        var response = await store.RunOnceAsync(request, _ => CaptureAsync(context, endpoint), context.RequestAborted);
        await WriteAsync(context, response);
    }

    private static bool Applies(HttpContext context) =>
        (HttpMethods.IsPost(context.Request.Method) || HttpMethods.IsPatch(context.Request.Method))
        && context.Request.Headers.ContainsKey(KeyHeader)
        && context.Request.Path.StartsWithSegments(ApiPath)
        && context.GetEndpoint() is not null;

    private static string ReadHeader(HttpContext context, string name)
    {
        var values = context.Request.Headers[name];
        var value = values.ToString();
        return values.Count == 1 && value.Length is > 0 and <= MaximumLength && value.All(char.IsAscii)
            ? value
            : throw new ValidationFailedException(name, $"{name} must be one value of 1 to {MaximumLength} characters.");
    }

    /// <summary>
    /// Runs the action into memory. Nothing may reach the client before the store has committed, and the store may run
    /// this again after a lost connection, so each run starts with a fresh request and response.
    /// </summary>
    private async Task<IdempotentResponse> CaptureAsync(HttpContext context, Endpoint? endpoint)
    {
        context.SetEndpoint(endpoint);
        context.Request.Body.Position = 0;

        var original = context.Features.GetRequiredFeature<IHttpResponseBodyFeature>();
        using var buffer = new MemoryStream();
        var captured = new StreamResponseBodyFeature(buffer, original);
        context.Features.Set<IHttpResponseBodyFeature>(captured);
        try
        {
            await next(context);
            await captured.CompleteAsync();
        }
        finally
        {
            context.Features.Set(original);
        }

        context.RequestAborted.ThrowIfCancellationRequested();
        var response = context.Response;
        var location = response.Headers.Location.ToString();
        return new IdempotentResponse(
            response.StatusCode,
            response.ContentType,
            location.Length == 0 ? null : location,
            Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length));
    }

    private static async Task WriteAsync(HttpContext context, IdempotentResponse stored)
    {
        var response = context.Response;
        response.StatusCode = stored.StatusCode;
        response.ContentType = stored.ContentType;
        if (stored.Location is not null)
        {
            response.Headers.Location = stored.Location;
        }

        if (stored.Body.Length > 0)
        {
            await response.WriteAsync(stored.Body, context.RequestAborted);
        }
    }
}
