using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Data;

/// <summary>
/// The changes that wait to be sent to the API. Each method is one transaction, so a change and its outbox entry are
/// saved together or not at all.
/// </summary>
public interface IOutboxRepository
{
    /// <summary>The entries of a user, the oldest first.</summary>
    Task<IReadOnlyList<OutboxEntry>> GetAllAsync(string userName);

    /// <summary>One entry, or null when it was sent or removed.</summary>
    Task<OutboxEntry?> GetAsync(Guid id);

    /// <summary>The status that waits to be sent, by tracking number.</summary>
    Task<IReadOnlyDictionary<string, ShipmentStatus>> GetPendingStatusesAsync();

    /// <summary>Adds the creation of a shipment and its local copy.</summary>
    Task AddShipmentAsync(OutboxEntry entry, CachedShipment shipment);

    /// <summary>Adds a change of status; the local copy shows it at once.</summary>
    Task AddStatusAsync(OutboxEntry entry);

    /// <summary>Adds an intake and saves it on this device.</summary>
    Task AddIntakeAsync(OutboxEntry entry, IntakeRecord intake);

    /// <summary>Keeps how the last attempt ended.</summary>
    Task UpdateAsync(OutboxEntry entry);

    /// <summary>Removes an entry that the API accepted and keeps the answer.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="answer">The shipment in the answer; null for an intake.</param>
    Task CompleteAsync(OutboxEntry entry, CachedShipment? answer);

    /// <summary>Replaces an entry, because sending it again needs a new id.</summary>
    Task ReplaceAsync(OutboxEntry old, OutboxEntry replacement);

    /// <summary>Gives up a change. A shipment that is only on this device is removed too; an intake stays.</summary>
    Task DiscardAsync(OutboxEntry entry);

    /// <summary>Calls back after the outbox changed until the result is disposed.</summary>
    IDisposable Watch(Action changed);
}
