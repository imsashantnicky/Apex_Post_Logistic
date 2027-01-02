using System.Net;
using System.Text.Json;
using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>Turns the exceptions of the typed client into the words of the user.</summary>
internal static class ApiErrorMapper
{
    private const string CurrentShipmentKey = "currentShipment";

    /// <summary>Maps an answer of the API that is not a success.</summary>
    /// <param name="exception">The exception of the typed client.</param>
    public static ApiError Map(ApiException exception) => exception switch
    {
        ApiException<ValidationProblemDetails> validation => ApiError.Of(ApiErrorKind.Validation) with
        {
            FieldErrors = FieldErrorsOf(validation.Result),
        },
        ApiException<ProblemDetails>
        {
            StatusCode: (int)HttpStatusCode.Conflict,
            Result: { Detail: { Length: > 0 } detail } problem,
        } => new ApiError(ApiErrorKind.Conflict, detail) { Current = CurrentOf(problem) },
        _ => ApiError.Of(KindOf((HttpStatusCode)exception.StatusCode)),
    };

    /// <summary>Which kind of error a status code stands for.</summary>
    /// <param name="statusCode">The status code of the answer.</param>
    public static ApiErrorKind KindOf(HttpStatusCode statusCode) => statusCode switch
    {
        // A success without the expected content, for example the sign-in page of a public Wi-Fi.
        < HttpStatusCode.BadRequest => ApiErrorKind.Network,
        HttpStatusCode.BadRequest => ApiErrorKind.Validation,
        HttpStatusCode.Unauthorized => ApiErrorKind.Unauthorized,
        HttpStatusCode.Forbidden => ApiErrorKind.Forbidden,
        HttpStatusCode.NotFound => ApiErrorKind.NotFound,
        HttpStatusCode.Conflict => ApiErrorKind.Conflict,
        HttpStatusCode.TooManyRequests => ApiErrorKind.TooManyRequests,
        HttpStatusCode.RequestTimeout or >= HttpStatusCode.InternalServerError => ApiErrorKind.Server,
        _ => ApiErrorKind.Unknown,
    };

    // Only a version conflict has it.
    private static ShipmentResponse? CurrentOf(ProblemDetails problem) =>
        problem.AdditionalProperties.TryGetValue(CurrentShipmentKey, out var value) && value is JsonElement json
            ? json.Deserialize<ShipmentResponse>(OutboxEntry.Json)
            : null;

    // The API's own keys, for example "Recipient.City"; the form has one line per field, so the first message counts.
    private static Dictionary<string, string> FieldErrorsOf(ValidationProblemDetails problem) =>
        (problem.Errors ?? new Dictionary<string, ICollection<string>>())
            .Where(field => field.Value.Count > 0)
            .ToDictionary(field => field.Key, field => field.Value.First());
}
