using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>Receives one parcel at the counter: photo, condition, notes and location, saved on this device.</summary>
public sealed partial class IntakeViewModel : ViewModelBase, IQueryAttributable
{
    private const double BytesPerKilobyte = 1024;

    private readonly PermissionService _permissions;
    private readonly IntakeService _intakes;
    private IntakePhoto? _photo;

    /// <summary>Creates the view model.</summary>
    /// <param name="permissions">Asks for the camera and the location.</param>
    /// <param name="intakes">Saves the intake.</param>
    public IntakeViewModel(PermissionService permissions, IntakeService intakes)
    {
        _permissions = permissions;
        _intakes = intakes;
        Title = "Receive at counter";
    }

    /// <summary>The parcel that is received.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string TrackingNumber { get; private set; } = string.Empty;

    /// <summary>Whether a photo is taken; without a camera an image file is chosen instead.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PhotoButtonText), nameof(IsCameraMissing))]
    public partial bool HasCamera { get; private set; } = true;

    /// <summary>Whether to explain that there is no camera.</summary>
    public bool IsCameraMissing => !HasCamera;

    /// <summary>What the photo button does now.</summary>
    public string PhotoButtonText => (HasCamera, PhotoPath) switch
    {
        (true, null) => "Take photo",
        (true, _) => "Retake photo",
        (false, null) => "Choose image file",
        _ => "Choose another file",
    };

    /// <summary>Where the photo of the parcel is on this device; null without a photo.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PhotoButtonText))]
    [NotifyCanExecuteChangedFor(nameof(RemovePhotoCommand))]
    public partial string? PhotoPath { get; private set; }

    /// <summary>The size of the saved photo, for example "Saved: 240 KB".</summary>
    [ObservableProperty]
    public partial string PhotoSize { get; private set; } = string.Empty;

    /// <summary>Test option of a Debug build: save the full-size original too and show both sizes.</summary>
    [ObservableProperty]
    public partial bool KeepOriginal { get; set; }

    /// <summary>The conditions to choose from.</summary>
    public IReadOnlyList<IntakeCondition> Conditions { get; } = Enum.GetValues<IntakeCondition>();

    /// <summary>The chosen condition.</summary>
    [ObservableProperty]
    public partial IntakeCondition Condition { get; set; }

    /// <summary>What else there is to say about the parcel; may stay empty.</summary>
    [ObservableProperty]
    public partial string Notes { get; set; } = string.Empty;

    /// <summary>Where the parcel was received; null until that is marked.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLocation), nameof(LocatedAtUtc))]
    public partial Location? Location { get; private set; }

    /// <summary>Whether there is a location to show.</summary>
    public bool HasLocation => Location is not null;

    /// <summary>When the device was at that location.</summary>
    public DateTime? LocatedAtUtc => Location?.Timestamp.UtcDateTime;

    /// <summary>How long the last request for the location took, or why it failed.</summary>
    [ObservableProperty]
    public partial string LocationStatus { get; private set; } = string.Empty;

    /// <summary>Test option of a Debug build: ask for High accuracy instead of the setting.</summary>
    [ObservableProperty]
    public partial bool UseHighAccuracy { get; set; }

    private bool HasNumber => TrackingNumber.Length > 0;

    private bool HasPhoto => PhotoPath is not null;

    /// <summary>Receives the number from the URI, or from the scanner when it returns.</summary>
    /// <param name="query">The query parameters.</param>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.TryGetValue(QueryKeys.ScannedValue, out var scanned))
        {
            TrackingNumber = (string)scanned;
        }
        else if (query.ReadText(QueryKeys.TrackingNumber) is { Length: > 0 } number)
        {
            TrackingNumber = number;
        }
    }

    [RelayCommand]
    private Task FindCameraAsync() =>
        RunSafelyAsync(async () => HasCamera = await DeviceCapabilities.HasCameraAsync());

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task ScanAsync() => RunSafelyAsync(() => AppRoutes.GoToAsync(AppRoutes.ScanFor(ScanPurpose.Intake)));

    // The old photo stays until there is a new one, so cancelling the camera loses nothing.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task GetPhotoAsync() => RunSafelyAsync(async () =>
    {
        ErrorMessage = string.Empty;
        if (HasCamera
            && await _permissions.CheckAndRequestAsync<Permissions.Camera>() != PermissionResult.Granted)
        {
            ErrorMessage = "The camera is not allowed. The intake can be saved without a photo.";
            return;
        }

        if (await PhotoService.GetAsync(HasCamera, DebugActions.AreVisible && KeepOriginal) is { } photo)
        {
            ShowPhoto(photo);
        }
    });

    [RelayCommand(CanExecute = nameof(HasPhoto))]
    private void RemovePhoto() => ShowPhoto(null);

    // Asks for the location only now, because the intake can be saved without it.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task MarkReceivedAsync() => RunSafelyAsync(async () =>
    {
        LocationStatus = string.Empty;
        if (!DeviceCapabilities.HasGps)
        {
            LocationStatus = "Location is not available on this device.";
            return;
        }

        if (await _permissions.CheckAndRequestAsync<Permissions.LocationWhenInUse>() != PermissionResult.Granted)
        {
            LocationStatus = "Location is not allowed. The intake can be saved without it.";
            return;
        }

        var accuracy = DebugActions.AreVisible && UseHighAccuracy
            ? GeolocationAccuracy.High
            : IntakeSettings.LocationAccuracy;
        var fix = await LocationService.GetAsync(accuracy);
        Location = fix.Location ?? Location;
        LocationStatus = fix.Location is null
            ? fix.Problem
            : $"Found in {fix.Milliseconds} ms ({accuracy} accuracy).";
    });

    [RelayCommand(CanExecute = nameof(HasNumber), AllowConcurrentExecutions = false)]
    private Task SaveAsync() => RunSafelyAsync(async () =>
    {
        await _intakes.AddAsync(new IntakeRecord
        {
            TrackingNumber = TrackingNumber,
            ReceivedAtUtc = DateTime.UtcNow,
            Condition = Condition,
            Notes = Notes.Trim(),
            PhotoFile = _photo?.FileName,
            Latitude = Location?.Latitude,
            Longitude = Location?.Longitude,
            AccuracyMetres = Location?.Accuracy,
        });
        await AppRoutes.GoToAsync(AppRoutes.Back);
    });

    private void ShowPhoto(IntakePhoto? photo)
    {
        var old = _photo;
        _photo = photo;
        PhotoPath = IntakeService.PathOf(photo?.FileName);
        PhotoSize = photo switch
        {
            null => string.Empty,
            { OriginalBytes: { } original } => $"Saved: {Kilobytes(photo.Bytes)}, original: {Kilobytes(original)}",
            _ => $"Saved: {Kilobytes(photo.Bytes)}",
        };
        if (old is not null)
        {
            PhotoService.Delete(old.FileName);
        }
    }

    private static string Kilobytes(long bytes) => $"{bytes / BytesPerKilobyte:N0} KB";
}
