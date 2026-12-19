using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ApexPost.Branch.ViewModels.Base;

/// <summary>An object that tells the bound page when one of its properties changes.</summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Stores a new value and reports the change; does nothing when the value is the same.</summary>
    /// <param name="field">The field behind the property.</param>
    /// <param name="value">The new value.</param>
    /// <param name="propertyName">The property; the compiler fills it in.</param>
    /// <returns>Whether the value changed.</returns>
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    /// <summary>Reports that a property has changed.</summary>
    /// <param name="propertyName">The property; the compiler fills it in.</param>
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
