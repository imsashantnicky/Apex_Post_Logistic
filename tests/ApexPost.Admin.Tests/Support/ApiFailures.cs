using ApexPost.Client;

namespace ApexPost.Admin.Tests.Support;

/// <summary>The exceptions the generated client throws, built the way it builds them.</summary>
public static class ApiFailures
{
    /// <summary>A fictional trace id, as the API puts it into ProblemDetails.</summary>
    public const string TraceId = "4bf92f3577b34da6a3ce929d0e0e4736";

    private static readonly IReadOnlyDictionary<string, IEnumerable<string>> NoHeaders =
        new Dictionary<string, IEnumerable<string>>();

    /// <summary>ApiException&lt;ProblemDetails&gt; with a status, a detail and the trace id.</summary>
    public static ApiException<ProblemDetails> Problem(int status, string? detail = null)
    {
        var problem = new ProblemDetails { Status = status, Title = "Problem", Detail = detail };
        problem.AdditionalProperties["traceId"] = TraceId;
        return new ApiException<ProblemDetails>("Problem", status, "{}", NoHeaders, problem, null);
    }

    /// <summary>ApiException&lt;ValidationProblemDetails&gt; (400) with field errors.</summary>
    public static ApiException<ValidationProblemDetails> Validation(Dictionary<string, string[]> errors)
    {
        var problem = new ValidationProblemDetails
        {
            Status = 400,
            Title = "One or more validation errors occurred.",
            Errors = errors.ToDictionary(pair => pair.Key, pair => (ICollection<string>)pair.Value),
        };
        problem.AdditionalProperties["traceId"] = TraceId;
        return new ApiException<ValidationProblemDetails>("Invalid", 400, "{}", NoHeaders, problem, null);
    }

    /// <summary>A plain ApiException whose body is raw JSON (no typed result).</summary>
    public static ApiException Raw(int status, string body) => new("Unexpected", status, body, NoHeaders, null);
}
