using System.Diagnostics;
using System.Text.Json;
using ApexPost.Client;

namespace ApexPost.Admin.Services;

/// <summary>
/// Turns what the typed client throws into an <see cref="ApiProblem"/>:
/// <c>ApiException&lt;ValidationProblemDetails&gt;</c>
/// with errors becomes field errors, every other status a fixed user message (for 409 chosen by the API's detail),
/// and network failures a "cannot be
/// reached" message. The reference is the API's <c>traceId</c>; when the API never answered it is the panel's own
/// trace id, which is the same id because traceparent flows from the panel to the API.
/// </summary>
public static class ProblemDetailsParser
{
    /// <summary>The user messages, one per kind (the brief's wording).</summary>
    public const string ValidationMessage = "Please correct the highlighted fields.";

    /// <inheritdoc cref="ValidationMessage"/>
    public const string UnauthorizedMessage = "Your session expired, please sign in again";

    /// <inheritdoc cref="ValidationMessage"/>
    public const string ForbiddenMessage = "You don't have permission to do this.";

    /// <inheritdoc cref="ValidationMessage"/>
    public const string NotFoundMessage = "Shipment not found.";

    /// <inheritdoc cref="ValidationMessage"/>
    public const string ConflictMessage = "Changed by someone else – reload.";

    /// <summary>The 409 message when the tracking number is taken.</summary>
    public const string DuplicateMessage = "A shipment with this tracking number already exists.";

    /// <summary>The 409 message when the shipment is Delivered or Failed.</summary>
    public const string FinalStatusMessage = "This shipment can no longer be changed.";

    /// <inheritdoc cref="ValidationMessage"/>
    public const string TooManyRequestsMessage = "Too many requests. Wait a minute and try again.";

    /// <inheritdoc cref="ValidationMessage"/>
    public const string ServerMessage = "Something went wrong on the server.";

    /// <inheritdoc cref="ValidationMessage"/>
    public const string NetworkMessage = "The API cannot be reached. Try again in a moment.";

    /// <summary>The ProblemDetails extension with the trace id.</summary>
    public const string TraceIdKey = "traceId";

    private const string DuplicateDetail = "already exists";

    private static readonly string[] FinalStatusDetails =
        ["can no longer change", "cannot move from Delivered", "cannot move from Failed"];

    private static readonly IReadOnlyDictionary<string, string[]> NoFieldErrors = new Dictionary<string, string[]>();

    /// <summary>The problem behind an exception of an API call.</summary>
    /// <param name="exception">What the typed client (or HttpClient) threw.</param>
    public static ApiProblem Parse(Exception exception) => exception switch
    {
        ApiException<ValidationProblemDetails> { Result.Errors: { Count: > 0 } errors } invalid => new ApiProblem(
            ApiProblemKind.Validation,
            ValidationMessage,
            invalid.Result.Detail,
            errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()),
            TraceIdOf(invalid)),
        ApiException api => FromStatus(api),
        HttpRequestException or TaskCanceledException or TimeoutException => new ApiProblem(
            ApiProblemKind.Network,
            NetworkMessage,
            null,
            NoFieldErrors,
            Activity.Current?.TraceId.ToHexString()),
        _ => throw new ArgumentException("Not an API failure.", nameof(exception), exception),
    };

    private static ApiProblem FromStatus(ApiException api)
    {
        var (kind, message) = api.StatusCode switch
        {
            400 => (ApiProblemKind.BadRequest, DetailOf(api) ?? ValidationMessage),
            401 => (ApiProblemKind.Unauthorized, UnauthorizedMessage),
            403 => (ApiProblemKind.Forbidden, ForbiddenMessage),
            404 => (ApiProblemKind.NotFound, NotFoundMessage),
            409 => (ApiProblemKind.Conflict, ConflictMessageFor(DetailOf(api))),
            429 => (ApiProblemKind.TooManyRequests, TooManyRequestsMessage),
            _ => (ApiProblemKind.Server, ServerMessage),
        };
        return new ApiProblem(kind, message, DetailOf(api), NoFieldErrors, TraceIdOf(api));
    }

    /// <summary>
    /// The API answers 409 for a taken tracking number, for a shipment that is Delivered or Failed and for a
    /// concurrent change; its detail tells them apart (ShipmentTrackingService and its exceptions).
    /// </summary>
    private static string ConflictMessageFor(string? detail) => detail switch
    {
        null => ConflictMessage,
        _ when detail.Contains(DuplicateDetail, StringComparison.Ordinal) => DuplicateMessage,
        _ when FinalStatusDetails.Any(final => detail.Contains(final, StringComparison.Ordinal))
            => FinalStatusMessage,
        _ => ConflictMessage,
    };

    private static string? DetailOf(ApiException api) => api switch
    {
        ApiException<ProblemDetails> { Result.Detail: { } detail } => detail,
        ApiException<ValidationProblemDetails> { Result.Detail: { } detail } => detail,
        _ => ReadJson(api.Response, "detail"),
    };

    private static string? TraceIdOf(ApiException api)
    {
        var extensions = api switch
        {
            ApiException<ProblemDetails> problem => problem.Result.AdditionalProperties,
            ApiException<ValidationProblemDetails> invalid => invalid.Result.AdditionalProperties,
            _ => null,
        };
        return extensions is not null && extensions.TryGetValue(TraceIdKey, out var traceId)
            ? traceId?.ToString()
            : ReadJson(api.Response, TraceIdKey);
    }

    private static string? ReadJson(string? body, string property)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty(property, out var value)
                && value.ValueKind == JsonValueKind.String
                    ? value.GetString()
                    : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
