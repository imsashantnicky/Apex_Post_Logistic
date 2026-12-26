namespace ApexPost.Branch.Behaviors;

/// <summary>
/// Checks an Entry while the user types and shows a wrong value on the outline around it: the parent goes to the
/// visual state Valid or Invalid, which the style FieldBorder draws.
/// </summary>
public abstract class EntryRuleBehavior : Behavior<Entry>
{
    private const string ValidState = "Valid";
    private const string InvalidState = "Invalid";

    /// <inheritdoc />
    protected override void OnAttachedTo(Entry bindable)
    {
        ArgumentNullException.ThrowIfNull(bindable);
        base.OnAttachedTo(bindable);
        bindable.TextChanged += OnTextChanged;
    }

    /// <inheritdoc />
    protected override void OnDetachingFrom(Entry bindable)
    {
        ArgumentNullException.ThrowIfNull(bindable);
        bindable.TextChanged -= OnTextChanged;
        base.OnDetachingFrom(bindable);
    }

    /// <summary>Whether the value is allowed.</summary>
    /// <param name="text">The text of the Entry.</param>
    protected abstract bool IsAllowed(string text);

    /// <summary>What the Entry shows instead of a new text; a rule that only checks returns it unchanged.</summary>
    /// <param name="newText">What the text became.</param>
    /// <param name="oldText">What it was.</param>
    protected virtual string Correct(string newText, string oldText) => newText;

    private void OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        var entry = (Entry)sender!;
        var text = e.NewTextValue ?? string.Empty;
        var corrected = Correct(text, e.OldTextValue ?? string.Empty);
        if (corrected != text)
        {
            // Raises TextChanged again, which then sets the state.
            entry.Text = corrected;
            return;
        }

        // A form that is emptied by the app is not wrong; a field the user has emptied is.
        var allowed = IsAllowed(text) || (text.Length == 0 && !entry.IsFocused);
        VisualStateManager.GoToState(entry.Parent as VisualElement ?? entry, allowed ? ValidState : InvalidState);
    }
}
