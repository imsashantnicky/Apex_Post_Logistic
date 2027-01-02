using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>
/// The data service of the app: it asks the API and keeps every answer, so each page that loads or changes a shipment
/// also updates the copy on this device. A change that waits in the outbox is shown on top of an answer, and a shipment
/// that was not sent yet comes from this device. The dashboard only counts, so its shipments are not kept.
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
        await cache.ShowPendingAsync(page.Items);
        return page;
    }

    /// <inheritdoc />
    public async Task<ShipmentResponse> GetShipmentAsync(
        string trackingNumber,
        CancellationToken cancellationToken = default)
    {
        if (await cache.GetAsync(trackingNumber) is { IsOnlyHere: true } notSent)
        {
            return notSent.ToResponse();
        }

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
    public async Task<ICollection<ScanResponse>> GetScansAsync(
        string trackingNumber,
        CancellationToken cancellationToken = default) =>
        await cache.GetAsync(trackingNumber) is { IsOnlyHere: true }
            ? []
            : await api.GetScansAsync(trackingNumber, cancellationToken);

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
    public async Task DeleteShipmentAsync(string trackingNumber, CancellationToken cancellationToken = default)
    {
        if (await cache.GetAsync(trackingNumber) is { IsOnlyHere: true })
        {
            throw new ApexApiException(
                new ApiError(ApiErrorKind.Conflict, "This shipment was not sent yet, so it can't be deleted."));
        }

        await api.DeleteShipmentAsync(trackingNumber, cancellationToken);
        await cache.ForgetAsync(trackingNumber);
    }

    private async Task<ShipmentResponse> KeepAsync(Task<ShipmentResponse> call)
    {
        var shipment = await call;
        await cache.KeepAsync(shipment);
        await cache.ShowPendingAsync([shipment]);
        return shipment;
    }
}
