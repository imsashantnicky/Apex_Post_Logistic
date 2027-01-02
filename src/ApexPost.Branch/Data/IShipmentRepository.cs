using ApexPost.Branch.Models;

namespace ApexPost.Branch.Data;

/// <summary>The shipments that are saved on this device.</summary>
public interface IShipmentRepository
{
    /// <summary>One shipment, or null when it is not saved.</summary>
    Task<CachedShipment?> GetAsync(string trackingNumber);

    /// <summary>One page, ordered by tracking number like the API, and how many there are in total.</summary>
    Task<(IReadOnlyList<CachedShipment> Shipments, int Total)> GetPageAsync(ShipmentQuery query);

    /// <summary>Saves a shipment; an older copy is replaced.</summary>
    Task SaveAsync(CachedShipment shipment);

    /// <summary>
    /// Saves a page of the API. Saved shipments that belong between its first and last one but are missing in it were
    /// deleted or no longer match, and are removed.
    /// </summary>
    /// <param name="query">What was asked.</param>
    /// <param name="shipments">The answer.</param>
    /// <param name="isLastPage">Whether nothing comes after it.</param>
    Task SavePageAsync(ShipmentQuery query, IReadOnlyList<CachedShipment> shipments, bool isLastPage);

    /// <summary>Removes a shipment, if it is saved.</summary>
    Task DeleteAsync(string trackingNumber);

    /// <summary>Reports the tracking numbers of changed shipments until the result is disposed.</summary>
    IDisposable Watch(Action<IReadOnlyList<string>> changed);
}
