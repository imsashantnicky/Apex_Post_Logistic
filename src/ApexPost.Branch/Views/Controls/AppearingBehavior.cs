using System.Windows.Input;

namespace ApexPost.Branch.Views.Controls;

/// <summary>
/// Runs a command each time the page appears, so a page loads without code-behind and shows fresh data again after the
/// user returns from a details or edit page.
/// </summary>
public sealed class AppearingBehavior : Behavior<Page>
{
    /// <summary>Identifies <see cref="Command"/>.</summary>
    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(AppearingBehavior));

    /// <summary>The command to run, usually LoadCommand.</summary>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <inheritdoc />
    protected override void OnAttachedTo(Page bindable)
    {
        ArgumentNullException.ThrowIfNull(bindable);
        base.OnAttachedTo(bindable);
        bindable.Appearing += OnAppearing;
    }

    /// <inheritdoc />
    protected override void OnDetachingFrom(Page bindable)
    {
        ArgumentNullException.ThrowIfNull(bindable);
        bindable.Appearing -= OnAppearing;
        base.OnDetachingFrom(bindable);
    }

    private void OnAppearing(object? sender, EventArgs e)
    {
        // A behavior doesn't inherit the BindingContext of its page.
        BindingContext = ((Page)sender!).BindingContext;
        if (Command?.CanExecute(null) == true)
        {
            Command.Execute(null);
        }
    }
}
