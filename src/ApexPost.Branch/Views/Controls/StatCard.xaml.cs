namespace ApexPost.Branch.Views.Controls;

/// <summary>A dashboard card: a caption, one number and a coloured bar.</summary>
public partial class StatCard : ContentView
{
    /// <summary>Identifies <see cref="Title"/>.</summary>
    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(StatCard), string.Empty);

    /// <summary>Identifies <see cref="Value"/>.</summary>
    public static readonly BindableProperty ValueProperty =
        BindableProperty.Create(nameof(Value), typeof(int), typeof(StatCard), 0);

    /// <summary>Identifies <see cref="BarColor"/>.</summary>
    public static readonly BindableProperty BarColorProperty =
        BindableProperty.Create(nameof(BarColor), typeof(Color), typeof(StatCard), Colors.Gray);

    /// <summary>Loads the control.</summary>
    public StatCard()
    {
        InitializeComponent();
    }

    /// <summary>What the number counts.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>The number.</summary>
    public int Value
    {
        get => (int)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>The colour of the bar on the left.</summary>
    public Color BarColor
    {
        get => (Color)GetValue(BarColorProperty);
        set => SetValue(BarColorProperty, value);
    }
}
