using System.Diagnostics;

namespace ApexPost.Branch.Services;

/// <summary>
/// A random number for this installation, made at the first start and kept in SecureStorage. It is not the serial number
/// of the device and survives a sign-out; removing the app removes it.
/// </summary>
/// <param name="storage">The secure storage.</param>
public sealed class DeviceIdService(ISecureStorage storage)
{
    private const string DeviceIdKey = "device-id";
    private const int ShownCharacters = 6;

    /// <summary>The id of this installation; known after <see cref="LoadAsync"/>.</summary>
    public Guid Id { get; private set; }

    /// <summary>The last characters of the id, enough to tell two counters apart.</summary>
    public string ShortId => Id.ToString()[^ShownCharacters..];

    /// <summary>Reads the id or makes one. When the device can't keep it, it is valid until the app closes.</summary>
    public async Task LoadAsync()
    {
        if (Id != Guid.Empty)
        {
            return;
        }

        try
        {
            if (Guid.TryParse(await storage.GetAsync(DeviceIdKey), out var stored))
            {
                Id = stored;
                return;
            }
        }
        catch (Exception exception)
        {
            Trace.TraceWarning($"The device id could not be read: {exception.GetType().Name}");
        }

        Id = Guid.NewGuid();
        try
        {
            storage.Remove(DeviceIdKey);
            await storage.SetAsync(DeviceIdKey, Id.ToString());
        }
        catch (Exception exception)
        {
            Trace.TraceWarning($"The device id could not be kept: {exception.GetType().Name}");
        }
    }
}
