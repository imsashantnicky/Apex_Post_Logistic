using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>Sends the changes of the outbox.</summary>
public interface IOutboxApi
{
    /// <summary>
    /// Sends one change with its id as the idempotency key and with the device id, so the API does it once, however
    /// often it is sent.
    /// </summary>
    /// <param name="entry">The change.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The shipment after the change; null for an intake.</returns>
    /// <exception cref="ApexApiException">The change was not accepted or the API could not be reached.</exception>
    Task<ShipmentResponse?> SendAsync(OutboxEntry entry, CancellationToken cancellationToken = default);
}
