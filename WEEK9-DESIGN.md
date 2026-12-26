# ApexPost Branch, Week 9 – design notes

Week 9 extends the branch app of [MAUI-DESIGN.md](MAUI-DESIGN.md).

## Toolkit migration: before and after

All view models use the source generators of CommunityToolkit.Mvvm. The hand-written `ObservableObject`,
`RelayCommand` and `AsyncRelayCommand` are deleted; they stay in the Git history (last on `main` at `cb84d98`).

The example is `ViewModels/ShipmentEditViewModel.cs`, the form with a rule for Save. It went from 295 to 225 lines.

**A required field that decides whether Save is possible.** Before, each of the six fields had this setter:

```csharp
public string RecipientName
{
    get;
    set
    {
        if (SetProperty(ref field, value ?? string.Empty))
        {
            SaveCommand.RaiseCanExecuteChanged();
        }
    }
} = string.Empty;
```

After:

```csharp
[ObservableProperty]
[NotifyCanExecuteChangedFor(nameof(SaveCommand))]
public partial string RecipientName { get; set; } = string.Empty;
```

**The Save command.** Before, it was a property that the constructor filled:

```csharp
public AsyncRelayCommand SaveCommand { get; }

SaveCommand = CreateCommand(SaveAsync, () => IsFilled && !IsBusy);   // in the constructor
```

After, the generator creates `SaveCommand` from the method:

```csharp
[RelayCommand(CanExecute = nameof(CanSave), AllowConcurrentExecutions = false)]
private Task SaveAsync() => RunApiAsync(async () => { /* unchanged */ });
```

What to know about the new version:

- **Partial properties, not fields.** `[ObservableProperty]` on a field gives warning MVVMTK0045 on Windows, and every
  warning is an error in this repository.
- **Unexpected exceptions.** The old command caught them; a toolkit command lets them end the app. `RunApiAsync` and
  `RunSafelyAsync` in `ViewModelBase` catch them now and show the same message as before.
- **`IsBusy` is in the base class,** where `[NotifyCanExecuteChangedFor]` can't name the commands of a derived class.
  `ViewModelBase` therefore calls `OnBusyChanged`, and the form refreshes Save and Cancel there.
- **Computed properties** use `[NotifyPropertyChangedFor]`: `HasError` follows `ErrorMessage`, and `PageText`,
  `CanGoPrevious` and `CanGoNext` follow the last answer of the API.
