using ApexPost.Branch.ViewModels.Base;
using ApexPost.Client;

namespace ApexPost.Branch.ViewModels;

/// <summary>One status chip above the shipments list.</summary>
/// <param name="text">The text on the chip.</param>
/// <param name="status">The status it filters by, or null for all.</param>
public sealed class StatusFilter(string text, ShipmentStatus? status) : ObservableObject
{
    /// <summary>The text on the chip.</summary>
    public string Text { get; } = text;

    /// <summary>The status it filters by, or null for all.</summary>
    public ShipmentStatus? Status { get; } = status;

    /// <summary>Whether the list shows this filter now.</summary>
    public bool IsSelected
    {
        get;
        set => SetProperty(ref field, value);
    }
}
