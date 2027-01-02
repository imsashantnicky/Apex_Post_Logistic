using ApexPost.Branch.Data;
using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>
/// Saves every change on this device first and then sends it. With a connection the user still gets the API's answer on
/// the form; without one the change waits in the outbox.
/// </summary>
/// <param name="outbox">The saved changes.</param>
/// <param name="shipments">The shipments on this device.</param>
/// <param name="sync">Sends the changes.</param>
/// <param name="session">Who makes the change.</param>
/// <param name="device">The id of this installation.</param>
public sealed class OutboxService(
    IOutboxRepository outbox,
    IShipmentRepository shipments,
    SyncService sync,
    SessionContext session,
    DeviceIdService device)
{
    // A form doesn't stay open longer than this; the change is safe and the sending goes on.
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(5);

    private string UserName => session.User?.UserName
        ?? throw new ApexApiException(ApiError.Of(ApiErrorKind.Unauthorized));

    /// <summary>Creates a shipment.</summary>
    /// <param name="request">The shipment.</param>
    /// <exception cref="ApexApiException">The number exists, or the API refused the shipment just now.</exception>
    public async Task CreateShipmentAsync(CreateShipmentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (await shipments.GetAsync(request.TrackingNumber) is not null)
        {
            throw new ApexApiException(
                new ApiError(ApiErrorKind.Conflict, $"Shipment {request.TrackingNumber} already exists."));
        }

        var entry = OutboxEntry.New(UserName, OutboxOperation.CreateShipment, request.TrackingNumber, request);
        await outbox.AddShipmentAsync(entry, CachedShipment.From(request, DateTime.UtcNow));
        await SendAndCheckAsync(entry);
    }

    /// <summary>Changes the status of a shipment.</summary>
    /// <param name="shown">The shipment as the user saw it; its version goes with the change.</param>
    /// <param name="status">The new status.</param>
    /// <returns>False when the shipment was changed by someone else, so the user has to choose a version.</returns>
    /// <exception cref="ApexApiException">The API refused the change just now.</exception>
    public async Task<bool> ChangeStatusAsync(ShipmentResponse shown, ShipmentStatus status)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var request = new UpdateStatusRequest { Status = status, Version = shown.Version };
        var entry = OutboxEntry.New(UserName, OutboxOperation.ChangeStatus, shown.TrackingNumber, request);
        await outbox.AddStatusAsync(entry);
        return await SendAndCheckAsync(entry);
    }

    /// <summary>Saves an intake. Nobody waits for the API: the parcel is at the counter in any case.</summary>
    /// <param name="intake">The intake.</param>
    public async Task AddIntakeAsync(IntakeRecord intake)
    {
        ArgumentNullException.ThrowIfNull(intake);
        var request = new CreateIntakeRequest
        {
            TrackingNumber = intake.TrackingNumber,
            Condition = Enum.Parse<Client.IntakeCondition>(intake.Condition.ToString()),
            Notes = intake.Notes.Length == 0 ? null : intake.Notes,
            Latitude = intake.Latitude,
            Longitude = intake.Longitude,
            AccuracyMetres = intake.AccuracyMetres,
            CapturedAtUtc = intake.ReceivedAtUtc,
            DeviceId = device.Id,
        };
        var entry = OutboxEntry.New(UserName, OutboxOperation.SaveIntake, intake.TrackingNumber, request);
        await outbox.AddIntakeAsync(entry, intake);
        _ = sync.SendAsync(isForced: false);
    }

    /// <summary>Whether changes of this shipment are not in the API yet.</summary>
    /// <param name="trackingNumber">The shipment.</param>
    public async Task<bool> HasChangesAsync(string trackingNumber) =>
        (await GetAllAsync()).Any(entry => entry.TrackingNumber == trackingNumber);

    /// <summary>What waits and what needs a decision.</summary>
    public async Task<OutboxSummary> GetSummaryAsync()
    {
        var entries = await GetAllAsync();
        var waiting = entries.Where(entry => entry.State == OutboxState.Waiting).ToList();
        var failed = waiting.FirstOrDefault(entry => entry.LastError is not null);
        return new OutboxSummary(
            waiting.Count,
            entries.Count - waiting.Count,
            failed?.LastError?.Details,
            failed?.NextAttemptAtUtc);
    }

    /// <summary>The changes that were refused or are in conflict, the oldest first.</summary>
    public async Task<IReadOnlyList<OutboxEntry>> GetProblemsAsync() =>
        [.. (await GetAllAsync()).Where(entry => entry.State != OutboxState.Waiting)];

    /// <summary>Gives up a change, so the version of the server counts.</summary>
    /// <param name="entry">The change.</param>
    public async Task DiscardAsync(OutboxEntry entry)
    {
        await outbox.DiscardAsync(entry);

        // A later change of the same shipment may have waited for this one.
        _ = sync.SendAsync(isForced: false);
    }

    /// <summary>
    /// Sends a change again on top of the version of the server. It gets a new id, because the API would repeat its
    /// first answer to the old one.
    /// </summary>
    /// <param name="entry">The change.</param>
    public async Task SendAgainAsync(OutboxEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var again = entry with
        {
            Id = Guid.NewGuid(),
            State = OutboxState.Waiting,
            Attempts = 0,
            LastError = null,
            ServerShipment = null,
        };
        if (entry is { Operation: OutboxOperation.ChangeStatus, ServerShipment: { } server })
        {
            var request = entry.Read<UpdateStatusRequest>();
            request.Version = server.Version;
            again = again.With(request);
        }

        await outbox.ReplaceAsync(entry, again);
        await sync.SendAsync(isForced: false);
    }

    /// <summary>Calls back after the outbox changed, until the result is disposed.</summary>
    /// <param name="changed">What to do.</param>
    public IDisposable Watch(Action changed) => outbox.Watch(changed);

    // Nobody is signed in any more when a session ends while a page is still open.
    private async Task<IReadOnlyList<OutboxEntry>> GetAllAsync() =>
        session.User is { } user ? await outbox.GetAllAsync(user.UserName) : [];

    // The user is still on the form, so a refused change is taken back and corrected there. Only when someone else
    // changed the shipment in the meantime does it stay, for the choice between the two versions.
    private async Task<bool> SendAndCheckAsync(OutboxEntry entry)
    {
        await Task.WhenAny(sync.SendAsync(isForced: false), Task.Delay(LongestWait));
        if (await outbox.GetAsync(entry.Id) is not { State: not OutboxState.Waiting } refused)
        {
            return true;
        }

        if (entry.Operation == OutboxOperation.ChangeStatus
            && refused.ServerShipment is { } server
            && server.Version != refused.Read<UpdateStatusRequest>().Version)
        {
            return false;
        }

        await outbox.DiscardAsync(refused);
        throw new ApexApiException(refused.LastError ?? ApiError.Of(ApiErrorKind.Unknown));
    }
}
