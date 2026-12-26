using System.Diagnostics;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The one scanner page. Its purpose decides what happens with a number that is scanned or typed.</summary>
public sealed partial class ScannerViewModel : ViewModelBase, IQueryAttributable
{
    // Long enough to notice, short enough not to slow down the next parcel.
    private static readonly TimeSpan FlashTime = TimeSpan.FromMilliseconds(600);
    private static readonly TimeSpan AcceptedVibration = TimeSpan.FromMilliseconds(60);
    private static readonly TimeSpan RejectedVibration = TimeSpan.FromMilliseconds(300);

    // The camera reads a label again and again while it is in view; it counts as new after it was away this long.
    private static readonly TimeSpan SameLabelTime = TimeSpan.FromSeconds(3);

    private readonly IShipmentDataService _data;
    private readonly PermissionService _permissions;
    private readonly Stopwatch _sinceOpened = Stopwatch.StartNew();
    private ScanPurpose _purpose;
    private OpenBag? _bag;
    private string _lastCode = string.Empty;
    private long _lastCodeSeen;
    private string _decodeTime = string.Empty;
    private bool _isHandling;

    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="permissions">Asks for the camera.</param>
    public ScannerViewModel(IShipmentDataService data, PermissionService permissions)
    {
        _data = data;
        _permissions = permissions;
        Title = "Scan";
    }

    /// <summary>What the page is doing, or what happened with the last number.</summary>
    [ObservableProperty]
    public partial string Status { get; private set; } = string.Empty;

    /// <summary>The flash that is shown now.</summary>
    [ObservableProperty]
    public partial ScanFeedback Feedback { get; private set; }

    /// <summary>Whether the camera may run: the device has a scanner and the user allowed the camera.</summary>
    [ObservableProperty]
    public partial bool IsCameraOn { get; private set; }

    /// <summary>Whether the torch is on.</summary>
    [ObservableProperty]
    public partial bool IsTorchOn { get; set; }

    /// <summary>A tracking number that is typed instead of scanned.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UseNumberCommand))]
    public partial string ManualNumber { get; set; } = string.Empty;

    /// <summary>The number that has no shipment yet, or empty; the page then offers to create it.</summary>
    [ObservableProperty]
    public partial string UnknownNumber { get; private set; } = string.Empty;

    /// <summary>How full the bag is; empty when the scanner is not used for a bag.</summary>
    public string BagCount => _bag is null ? string.Empty : $"{_bag.Items.Count} of {_bag.Limit} in the bag";

    private bool HasNumber => TrackingNumber.IsValid(ManualNumber);

    /// <summary>Receives the purpose from the URI, and the bag as an object.</summary>
    /// <param name="query">The query parameters.</param>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (Enum.TryParse<ScanPurpose>(query.ReadText(QueryKeys.Purpose), ignoreCase: true, out var purpose))
        {
            _purpose = purpose;
        }

        if (query.TryGetValue(QueryKeys.Bag, out var bag))
        {
            _bag = (OpenBag)bag;
            OnPropertyChanged(nameof(BagCount));
        }
    }

    // Asks for the camera when the page opens. Typing a number works without it.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task StartCameraAsync() => RunSafelyAsync(async () =>
    {
        if (IsCameraOn)
        {
            return;
        }

        if (!DeviceCapabilities.HasCameraScanner)
        {
            Status = "Camera scanning isn't available on this device. Type the tracking number instead.";
            return;
        }

        IsCameraOn = await _permissions.CheckAndRequestAsync<Permissions.Camera>() == PermissionResult.Granted;
        Status = IsCameraOn
            ? "Hold the label inside the frame."
            : "The camera is not allowed. Type the tracking number instead.";
    });

    // A code the camera has read, which can be anything.
    [RelayCommand]
    private async Task ReadCodeAsync(string code)
    {
        var isSameLabel = code == _lastCode && Stopwatch.GetElapsedTime(_lastCodeSeen) < SameLabelTime;
        if (_isHandling && !isSameLabel)
        {
            return;
        }

        _lastCode = code;
        _lastCodeSeen = Stopwatch.GetTimestamp();
        if (isSameLabel)
        {
            return;
        }

        // Only the first code after the page opened has a decode time that means something.
        _decodeTime = _sinceOpened.IsRunning ? $" Read in {_sinceOpened.ElapsedMilliseconds} ms." : string.Empty;
        _sinceOpened.Stop();
        await HandleAsync(code.Trim());
    }

    [RelayCommand(CanExecute = nameof(HasNumber), AllowConcurrentExecutions = false)]
    private Task UseNumberAsync()
    {
        _decodeTime = string.Empty;
        return HandleAsync(ManualNumber);
    }

    // The form replaces the scanner, with the number filled in.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task CreateShipmentAsync() =>
        RunSafelyAsync(() => AppRoutes.GoToAsync($"{AppRoutes.Back}/{AppRoutes.Create(UnknownNumber)}"));

    private async Task HandleAsync(string number)
    {
        if (_isHandling)
        {
            return;
        }

        _isHandling = true;
        UnknownNumber = string.Empty;
        try
        {
            await RunSafelyAsync(() => TrackingNumber.IsValid(number)
                ? UseAsync(number)
                : FlashAsync(ScanFeedback.Rejected, $"\"{number}\" is not a tracking number."));
        }
        finally
        {
            _isHandling = false;
        }
    }

    private Task UseAsync(string number) => _purpose switch
    {
        ScanPurpose.Find => FindAsync(number),
        ScanPurpose.Bag when _bag is not null => AddToBagAsync(_bag, number),
        _ => ReturnAsync(number),
    };

    private async Task FindAsync(string number)
    {
        Status = $"Looking for {number}…";
        var exists = false;
        await RunApiAsync(async () => exists = await ExistsAsync(number));
        if (exists)
        {
            await FlashAsync(ScanFeedback.Accepted, $"{number} found.");
            await AppRoutes.GoToAsync($"{AppRoutes.Back}/{AppRoutes.DetailsOf(number)}");
        }
        else if (HasError)
        {
            await FlashAsync(ScanFeedback.Rejected, $"{number} could not be checked.");
        }
        else
        {
            UnknownNumber = number;
            await FlashAsync(ScanFeedback.Rejected, $"There is no shipment {number}.");
        }
    }

    private async Task<bool> ExistsAsync(string number)
    {
        try
        {
            await _data.GetShipmentAsync(number);
            return true;
        }
        catch (ApexApiException exception) when (exception.Error.Kind == ApiErrorKind.NotFound)
        {
            return false;
        }
    }

    // The scanner stays open for the next parcel.
    private Task AddToBagAsync(OpenBag bag, string number)
    {
        if (!bag.TryAdd(number))
        {
            return FlashAsync(ScanFeedback.Rejected, $"{number} is already in the bag.");
        }

        ManualNumber = string.Empty;
        OnPropertyChanged(nameof(BagCount));
        return FlashAsync(ScanFeedback.Accepted, $"{number} added.");
    }

    // Gives the number to the page below.
    private async Task ReturnAsync(string number)
    {
        await FlashAsync(ScanFeedback.Accepted, $"{number} read.");
        await AppRoutes.GoToAsync(AppRoutes.Back, new ShellNavigationQueryParameters
        {
            [QueryKeys.ScannedValue] = number,
            [QueryKeys.ScannedFor] = _purpose,
        });
    }

    private async Task FlashAsync(ScanFeedback feedback, string status)
    {
        Status = status + _decodeTime;
        Feedback = feedback;
        if (Vibration.Default.IsSupported)
        {
            Vibration.Default.Vibrate(feedback == ScanFeedback.Accepted ? AcceptedVibration : RejectedVibration);
        }

        await Task.Delay(FlashTime);
        Feedback = ScanFeedback.None;
    }
}
