namespace ApexPost.Admin.Services;

/// <summary>An API failure turned into what the user sees.</summary>
/// <param name="Kind">The kind of failure.</param>
/// <param name="Message">The sentence for the user.</param>
/// <param name="Detail">The API's own detail (business rule text), if it sent one.</param>
/// <param name="FieldErrors">Field name (as the API sent it) to messages; empty unless Validation.</param>
/// <param name="Reference">The trace id to quote when reporting it (the API's, or the panel's own).</param>
public sealed record ApiProblem(
    ApiProblemKind Kind,
    string Message,
    string? Detail,
    IReadOnlyDictionary<string, string[]> FieldErrors,
    string? Reference)
{
    /// <summary>Whether it is shown as a snackbar (server and network errors) instead of on the page.</summary>
    public bool IsTransient => Kind is ApiProblemKind.Server or ApiProblemKind.Network;
}
