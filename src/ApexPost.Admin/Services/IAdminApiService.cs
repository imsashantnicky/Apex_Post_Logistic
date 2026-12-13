using ApexPost.Admin.Models;
using ApexPost.Client;

namespace ApexPost.Admin.Services;

/// <summary>
/// What the pages need from the API, on top of the typed client <see cref="IApexPostApiClient"/>. Pages depend on
/// this interface, so bUnit tests replace it with a mock; failures arrive as the client's ApiException.
/// </summary>
public interface IAdminApiService
{
    /// <summary>One page of shipments, optionally of one status and one city.</summary>
    Task<PagedResponseOfShipmentResponse> ListAsync(
        int page,
        int pageSize,
        ShipmentStatus? status,
        string? city,
        CancellationToken cancellationToken);

    /// <summary>One shipment.</summary>
    Task<ShipmentResponse> GetAsync(string trackingNumber, CancellationToken cancellationToken);

    /// <summary>The scans of one shipment, oldest first.</summary>
    Task<IReadOnlyList<ScanResponse>> GetScansAsync(string trackingNumber, CancellationToken cancellationToken);

    /// <summary>Creates a shipment from the form.</summary>
    Task<ShipmentResponse> CreateAsync(ShipmentFormModel form, CancellationToken cancellationToken);

    /// <summary>Replaces recipient and weight (PUT).</summary>
    Task<ShipmentResponse> ReplaceAsync(
        string trackingNumber,
        ShipmentFormModel form,
        CancellationToken cancellationToken);

    /// <summary>Moves the status forward (PATCH).</summary>
    Task<ShipmentResponse> ChangeStatusAsync(
        string trackingNumber,
        ShipmentStatus status,
        CancellationToken cancellationToken);

    /// <summary>Deletes a shipment that is still Created.</summary>
    Task DeleteAsync(string trackingNumber, CancellationToken cancellationToken);

    /// <summary>The number of shipments in each status (the dashboard).</summary>
    Task<IReadOnlyDictionary<ShipmentStatus, int>> CountByStatusAsync(CancellationToken cancellationToken);
}
