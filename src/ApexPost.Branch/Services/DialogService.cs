namespace ApexPost.Branch.Services;

/// <summary>Shows the questions of <see cref="IDialogService"/> as an alert on the page that is shown now.</summary>
public sealed class DialogService : IDialogService
{
    private const string Cancel = "Cancel";

    /// <inheritdoc />
    public Task<bool> ConfirmAsync(string title, string question, string accept) =>
        CurrentPage.DisplayAlertAsync(title, question, accept, Cancel);

    private static Page CurrentPage => Application.Current!.Windows[0].Page!;
}
