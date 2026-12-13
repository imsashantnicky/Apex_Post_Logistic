using ApexPost.Admin.Auth;
using ApexPost.Client;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;

namespace ApexPost.Admin.Services;

/// <summary>
/// The one place pages send API failures to. It parses them (<see cref="ProblemDetailsParser"/>) and does what is
/// the same on every page: 401 ends the session (the layout then goes to /login?expired=true), and server and
/// network errors become a snackbar with the reference id. The page shows the rest (field errors, 403, 404, 409).
/// </summary>
public sealed class ApiErrorHandler(ISnackbar snackbar, AdminSession session)
{
    /// <summary>Whether an exception is an API failure this handler understands (and not a bug).</summary>
    public static bool IsApiFailure(Exception exception) =>
        exception is ApiException or HttpRequestException or TaskCanceledException or TimeoutException;

    /// <summary>Parses the failure and applies the shared reactions; the page shows the returned problem.</summary>
    /// <param name="exception">What the API call threw.</param>
    public ApiProblem Handle(Exception exception)
    {
        var problem = ProblemDetailsParser.Parse(exception);
        if (problem.Kind == ApiProblemKind.Unauthorized)
        {
            session.Expire();
        }
        else if (problem.IsTransient)
        {
            snackbar.Add($"{problem.Message} Reference: {problem.Reference ?? "none"}", Severity.Error);
        }

        return problem;
    }

    /// <summary>
    /// Puts the API's field errors on the matching inputs of the form (ValidationMessageStore), so they show next to
    /// the fields and in the summary. "Recipient.Name", "recipientName" and "$.recipient.name" all match the
    /// property RecipientName; an error for an unknown field goes to the summary only.
    /// </summary>
    /// <param name="problem">A <see cref="ApiProblemKind.Validation"/> problem.</param>
    /// <param name="context">The form's edit context.</param>
    /// <param name="store">The form's server-error store (cleared first).</param>
    public static void ShowFieldErrors(ApiProblem problem, EditContext context, ValidationMessageStore store)
    {
        ArgumentNullException.ThrowIfNull(problem);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(store);
        store.Clear();
        var properties = context.Model.GetType().GetProperties();
        foreach (var (key, messages) in problem.FieldErrors)
        {
            var property = properties.FirstOrDefault(candidate => Normalise(candidate.Name) == Normalise(key));
            store.Add(new FieldIdentifier(context.Model, property?.Name ?? string.Empty), messages);
        }

        context.NotifyValidationStateChanged();
    }

    private static string Normalise(string name) =>
        string.Concat(name.Replace("$.", string.Empty, StringComparison.Ordinal)
            .Where(character => character is not ('.' or '_' or '[' or ']'))).ToUpperInvariant();
}
