namespace ApexPost.Branch.Services;

/// <summary>Asks the user something, so that a view model never opens a dialog itself.</summary>
public interface IDialogService
{
    /// <summary>Asks the user to confirm something that can't be undone.</summary>
    /// <param name="title">The title of the question.</param>
    /// <param name="question">The question.</param>
    /// <param name="accept">The text of the button that confirms; the other button is Cancel.</param>
    /// <returns>Whether the user confirmed.</returns>
    Task<bool> ConfirmAsync(string title, string question, string accept);
}
