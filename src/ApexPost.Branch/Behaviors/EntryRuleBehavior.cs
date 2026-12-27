namespace ApexPost.Branch.Behaviors;

/// <summary>
/// Checks an Entry or a SearchBar while the user types and shows a wrong value on the outline around it: the parent goes to the
/// visual state Valid or Invalid, which the style FieldBorder draws.
/// </summary>
public abstract class EntryRuleBehavior : Behavior<InputView>
{
    private const string ValidState = "Valid";
    private const string InvalidState = "Invalid";

    /// <inheritdoc />
    protected override void OnAttachedTo(InputView bindable)
    {
        ArgumentNullException.ThrowIfNull(bindable);
        base.OnAttachedTo(bindable);
        bindable.TextChanged += OnTextChanged;
    }

    /// <inheritdoc />
    protected override void OnDetachingFrom(InputView bindable)
    {
        ArgumentNullException.ThrowIfNull(bindable);
        bindable.TextChanged -= OnTextChanged;
        base.OnDetachingFrom(bindable);
    }

    /// <summary>Whether the value is allowed.</summary>
    /// <param name="text">The text of the field.</param>
    protected abstract bool IsAllowed(string text);

    /// <summary>What the field shows instead of a new text; a rule that only checks returns it unchanged.</summary>
    /// <param name="newText">What the text became.</param>
    /// <param name="oldText">What it was.</param>
    protected virtual string Correct(string newText, string oldText) => newText;

    private void OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        var field = (InputView)sender!;
        var text = e.NewTextValue ?? string.Empty;
        var corrected = Correct(text, e.OldTextValue ?? string.Empty);
        if (corrected != text)
        {
            // Raises TextChanged again, which then sets the state.
            field.Text = corrected;
            return;
        }

        // An empty field is not wrong yet; Save stays disabled until it is filled.
        var allowed = text.Length == 0 || IsAllowed(text);
        VisualStateManager.GoToState(field.Parent as VisualElement ?? field, allowed ? ValidState : InvalidState);
    }
}
