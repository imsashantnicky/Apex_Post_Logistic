using System.Diagnostics;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using ApexPost.Client;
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
    private string _lastCode = string.Empty;
    private long _lastCodeSeen;
    private string _lastNumber = string.Empty;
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

    /// <summary>The bag that is being filled; null when the scanner is not used for a bag.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsForBag))]
    public partial OpenBag? Bag { get; private set; }

    /// <summary>Whether to show the count of the bag.</summary>
    public bool IsForBag => Bag is not null;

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
            Bag = (OpenBag)bag;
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
        var number = code.Trim();
        await HandleAsync(number, mayStillBeInView: number == _lastNumber);
    }

    [RelayCommand(CanExecute = nameof(HasNumber), AllowConcurrentExecutions = false)]
    private Task UseNumberAsync()
    {
        _decodeTime = string.Empty;
        return HandleAsync(ManualNumber, mayStillBeInView: false);
    }

    // The form replaces the scanner, with the number filled in.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task CreateShipmentAsync() =>
        RunSafelyAsync(() => AppRoutes.GoToAsync($"{AppRoutes.Back}/{AppRoutes.Create(UnknownNumber)}"));

    // The camera reports only what it reads. A label that it missed for a while looks the same as one that was taken
    // away and shown again, so "may still be in view" means: no other parcel was read or typed since.
    private async Task HandleAsync(string number, bool mayStillBeInView)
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
                ? UseAsync(number, mayStillBeInView)
                : FlashAsync(ScanFeedback.Rejected, $"\"{number}\" is not a tracking number."));
        }
        finally
        {
            _isHandling = false;
        }
    }

    private Task UseAsync(string number, bool mayStillBeInView)
    {
        _lastNumber = number;
        return _purpose switch
        {
            ScanPurpose.Find => FindAsync(number),
            ScanPurpose.Bag when Bag is not null => AddToBagAsync(Bag, number, mayStillBeInView),
            _ => ReturnAsync(number),
        };
    }

    private async Task FindAsync(string number)
    {
        if (await LookUpAsync(number) is not null)
        {
            await FlashAsync(ScanFeedback.Accepted, $"{number} found.");
            await AppRoutes.GoToAsync($"{AppRoutes.Back}/{AppRoutes.DetailsOf(number)}");
        }
        else if (!HasError)
        {
            UnknownNumber = number;
        }
    }

    // The scanner stays open for the next parcel. The API is asked last, because the other two answers need no call.
    // A duplicate is always refused, but counted only when it is certainly a new scan.
    private async Task AddToBagAsync(OpenBag bag, string number, bool mayStillBeInView)
    {
        if (bag.Contains(number))
        {
            if (!mayStillBeInView)
            {
                bag.CountDuplicate();
            }

            await FlashAsync(ScanFeedback.Rejected, $"{number} is already in the bag.");
        }
        else if (bag.IsFull)
        {
            await FlashAsync(ScanFeedback.Rejected, $"The bag is full. {number} was not added. Close the bag first.");
        }
        else if (await LookUpAsync(number) is { } shipment)
        {
            bag.Items.Add(new BagItem(number, shipment.Recipient.City, shipment.Status));
            ManualNumber = string.Empty;
            await FlashAsync(ScanFeedback.Accepted, $"{number} added.");
        }
    }

    // Asks the API for the shipment. Without one it has already told the user why.
    private async Task<ShipmentResponse?> LookUpAsync(string number)
    {
        Status = $"Looking for {number}…";
        ShipmentResponse? shipment = null;
        await RunApiAsync(async () => shipment = await FindShipmentAsync(number));
        if (shipment is null)
        {
            await FlashAsync(
                ScanFeedback.Rejected,
                HasError ? $"{number} could not be checked." : $"There is no shipment {number}.");
        }

        return shipment;
    }

    private async Task<ShipmentResponse?> FindShipmentAsync(string number)
    {
        try
        {
            return await _data.GetShipmentAsync(number);
        }
        catch (ApexApiException exception) when (exception.Error.Kind == ApiErrorKind.NotFound)
        {
            return null;
        }
    }

    // Gives the number to the page below, but only when the API has the shipment. Otherwise the scanner stays open.
    private async Task ReturnAsync(string number)
    {
        if (await LookUpAsync(number) is null)
        {
            return;
        }

        await FlashAsync(ScanFeedback.Accepted, $"{number} found.");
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
