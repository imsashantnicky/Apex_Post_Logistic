using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>
/// The data service of the app: it asks the API and keeps every answer, so each page that loads or changes a shipment
/// also updates the copy on this device. The dashboard only counts, so its shipments are not kept.
/// </summary>
/// <param name="api">Calls the API.</param>
/// <param name="cache">Keeps the answers.</param>
public sealed class CachingShipmentDataService(IShipmentDataService api, ShipmentCacheService cache)
    : IShipmentDataService
{
    /// <inheritdoc />
    public event EventHandler? SessionExpired
    {
        add => api.SessionExpired += value;
        remove => api.SessionExpired -= value;
    }

    /// <inheritdoc />
    public Task<UserSession> SignInAsync(
        string userName,
        string password,
        CancellationToken cancellationToken = default) => api.SignInAsync(userName, password, cancellationToken);

#if DEBUG
    /// <inheritdoc />
    public Task<UserSession> SignInAsTestCourierAsync(CancellationToken cancellationToken = default) =>
        api.SignInAsTestCourierAsync(cancellationToken);

#endif
    /// <inheritdoc />
    public void SignOut() => api.SignOut();

    /// <inheritdoc />
    public Task<DashboardSummary> GetDashboardAsync(CancellationToken cancellationToken = default) =>
        api.GetDashboardAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<PagedResponseOfShipmentResponse> ListShipmentsAsync(
        ShipmentQuery query,
        CancellationToken cancellationToken = default)
    {
        var page = await api.ListShipmentsAsync(query, cancellationToken);
        await cache.KeepPageAsync(query, page);
        return page;
    }

    /// <inheritdoc />
    public async Task<ShipmentResponse> GetShipmentAsync(
        string trackingNumber,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await KeepAsync(api.GetShipmentAsync(trackingNumber, cancellationToken));
        }
        catch (ApexApiException exception) when (exception.Error.Kind == ApiErrorKind.NotFound)
        {
            await cache.ForgetAsync(trackingNumber);
            throw;
        }
    }

    /// <inheritdoc />
    public Task<ICollection<ScanResponse>> GetScansAsync(
        string trackingNumber,
        CancellationToken cancellationToken = default) => api.GetScansAsync(trackingNumber, cancellationToken);

    /// <inheritdoc />
    public Task<ShipmentResponse> CreateShipmentAsync(
        CreateShipmentRequest request,
        CancellationToken cancellationToken = default) =>
        KeepAsync(api.CreateShipmentAsync(request, cancellationToken));

    /// <inheritdoc />
    public Task<ShipmentResponse> UpdateShipmentAsync(
        string trackingNumber,
        UpdateShipmentRequest request,
        CancellationToken cancellationToken = default) =>
        KeepAsync(api.UpdateShipmentAsync(trackingNumber, request, cancellationToken));

    /// <inheritdoc />
    public Task<ShipmentResponse> ChangeStatusAsync(
        string trackingNumber,
        ShipmentStatus status,
        CancellationToken cancellationToken = default) =>
        KeepAsync(api.ChangeStatusAsync(trackingNumber, status, cancellationToken));

    /// <inheritdoc />
    public async Task DeleteShipmentAsync(string trackingNumber, CancellationToken cancellationToken = default)
    {
        await api.DeleteShipmentAsync(trackingNumber, cancellationToken);
        await cache.ForgetAsync(trackingNumber);
    }

    private async Task<ShipmentResponse> KeepAsync(Task<ShipmentResponse> call)
    {
        var shipment = await call;
        await cache.KeepAsync(shipment);
        return shipment;
    }
}
