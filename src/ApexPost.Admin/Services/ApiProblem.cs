namespace ApexPost.Admin.Services;

/// <summary>An API failure turned into what the user sees.</summary>
/// <param name="Kind">The kind of failure.</param>
/// <param name="Message">The sentence for the user.</param>
/// <param name="Detail">The API's own detail (business rule text), if it sent one.</param>
/// <param name="FieldErrors">Field name (as the API sent it) to messages; empty unless <see cref="ApiProblemKind.Validation"/>.</param>
/// <param name="Reference">The trace id to quote when reporting the problem (the API's traceId, or the panel's own).</param>
public sealed record ApiProblem(
    ApiProblemKind Kind,
    string Message,
    string? Detail,
    IReadOnlyDictionary<string, string[]> FieldErrors,
    string? Reference)
{
    /// <summary>Whether the user should see it as a snackbar (server and network errors) rather than on the page.</summary>
    public bool IsTransient => Kind is ApiProblemKind.Server or ApiProblemKind.Network;
}
