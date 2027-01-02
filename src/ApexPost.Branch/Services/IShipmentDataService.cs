using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>
/// Everything the app asks of the back end. It uses the DTOs of the Week 4 typed client, so the in-memory and the API
/// version return identical shapes. Every method throws <see cref="ApexApiException"/> when the call fails.
/// </summary>
public interface IShipmentDataService
{
    /// <summary>Raised when the session has ended (a 401 on any call except sign-in). The tokens are gone then.</summary>
    event EventHandler? SessionExpired;

    /// <summary>Signs in and keeps the tokens for the calls that follow.</summary>
    Task<UserSession> SignInAsync(string userName, string password, CancellationToken cancellationToken = default);

#if DEBUG
    /// <summary>Signs in as courier CR-101, who may not create, edit or delete, to show the 403 of the API.</summary>
    Task<UserSession> SignInAsTestCourierAsync(CancellationToken cancellationToken = default);

#endif
    /// <summary>Forgets the user and the tokens.</summary>
    void SignOut();

    /// <summary>The numbers on the dashboard.</summary>
    Task<DashboardSummary> GetDashboardAsync(CancellationToken cancellationToken = default);

    /// <summary>One page of shipments, ordered by tracking number.</summary>
    Task<PagedResponseOfShipmentResponse> ListShipmentsAsync(
        ShipmentQuery query,
        CancellationToken cancellationToken = default);

    /// <summary>One shipment with its latest scan.</summary>
    Task<ShipmentResponse> GetShipmentAsync(string trackingNumber, CancellationToken cancellationToken = default);

    /// <summary>The scan history of a shipment, oldest first.</summary>
    Task<ICollection<ScanResponse>> GetScansAsync(
        string trackingNumber,
        CancellationToken cancellationToken = default);

    /// <summary>Registers a shipment, which starts as Created.</summary>
    Task<ShipmentResponse> CreateShipmentAsync(
        CreateShipmentRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Replaces the recipient and weight; the status does not change.</summary>
    Task<ShipmentResponse> UpdateShipmentAsync(
        string trackingNumber,
        UpdateShipmentRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Moves a shipment forward to another status.</summary>
    Task<ShipmentResponse> ChangeStatusAsync(
        string trackingNumber,
        ShipmentStatus status,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes a shipment that is still Created.</summary>
    Task DeleteShipmentAsync(string trackingNumber, CancellationToken cancellationToken = default);
}
