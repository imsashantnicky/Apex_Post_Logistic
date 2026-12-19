using System.Net;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>Turns the exceptions of the typed client into the words of the user.</summary>
internal static class ApiErrorMapper
{
    /// <summary>Maps an answer of the API that is not a success.</summary>
    /// <param name="exception">The exception of the typed client.</param>
    public static ApiError Map(ApiException exception) => exception switch
    {
        ApiException<ValidationProblemDetails> validation => ApiError.Of(ApiErrorKind.Validation) with
        {
            FieldErrors = FieldErrorsOf(validation.Result),
        },
        ApiException<ProblemDetails> { StatusCode: (int)HttpStatusCode.Conflict, Result.Detail: { Length: > 0 } detail }
            => new ApiError(ApiErrorKind.Conflict, detail),
        _ => ApiError.Of(KindOf((HttpStatusCode)exception.StatusCode)),
    };

    /// <summary>Which kind of error a status code stands for.</summary>
    /// <param name="statusCode">The status code of the answer.</param>
    public static ApiErrorKind KindOf(HttpStatusCode statusCode) => statusCode switch
    {
        HttpStatusCode.BadRequest => ApiErrorKind.Validation,
        HttpStatusCode.Unauthorized => ApiErrorKind.Unauthorized,
        HttpStatusCode.Forbidden => ApiErrorKind.Forbidden,
        HttpStatusCode.NotFound => ApiErrorKind.NotFound,
        HttpStatusCode.Conflict => ApiErrorKind.Conflict,
        HttpStatusCode.TooManyRequests => ApiErrorKind.TooManyRequests,
        _ => ApiErrorKind.Unknown,
    };

    // The API's own keys, for example "Recipient.City"; the form has one line per field, so the first message counts.
    private static Dictionary<string, string> FieldErrorsOf(ValidationProblemDetails problem) =>
        (problem.Errors ?? new Dictionary<string, ICollection<string>>())
            .Where(field => field.Value.Count > 0)
            .ToDictionary(field => field.Key, field => field.Value.First());
}
