using ApexPost.Admin.Models;
using ApexPost.Client;

namespace ApexPost.Admin.Services;

/// <summary>
/// The pages' gateway to the API: a thin wrapper around the generated <see cref="IApexPostApiClient"/> that maps the
/// form to the v2 request DTOs and builds the dashboard counts. No HTTP, URLs or JSON here; the typed client owns
/// all of that, and <see cref="Auth.BearerTokenHandler"/> adds the token.
/// </summary>
public sealed class AdminApiService(IApexPostApiClient client) : IAdminApiService
{
    /// <inheritdoc />
    public Task<PagedResponseOfShipmentResponse> ListAsync(
        int page,
        int pageSize,
        ShipmentStatus? status,
        string? city,
        CancellationToken cancellationToken) =>
        client.ListShipmentsAsync(
            page,
            pageSize,
            status,
            string.IsNullOrWhiteSpace(city) ? null : city,
            cancellationToken);

    /// <inheritdoc />
    public Task<ShipmentResponse> GetAsync(string trackingNumber, CancellationToken cancellationToken) =>
        client.GetShipmentAsync(trackingNumber, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<ScanResponse>> GetScansAsync(
        string trackingNumber,
        CancellationToken cancellationToken) =>
        [.. await client.GetScansAsync(trackingNumber, cancellationToken).ConfigureAwait(false)];

    /// <inheritdoc />
    public Task<ShipmentResponse> CreateAsync(ShipmentFormModel form, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);
        return client.CreateShipmentAsync(
            new CreateShipmentRequest
            {
                TrackingNumber = form.TrackingNumber.Trim(),
                Recipient = form.ToRecipient(),
                WeightKg = form.WeightKg,
            },
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<ShipmentResponse> ReplaceAsync(
        string trackingNumber,
        ShipmentFormModel form,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);
        return client.ReplaceShipmentAsync(
            trackingNumber,
            new UpdateShipmentRequest { Recipient = form.ToRecipient(), WeightKg = form.WeightKg },
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<ShipmentResponse> ChangeStatusAsync(
        string trackingNumber,
        ShipmentStatus status,
        CancellationToken cancellationToken) =>
        client.ChangeShipmentStatusAsync(
            trackingNumber,
            new UpdateStatusRequest { Status = status },
            cancellationToken);

    /// <inheritdoc />
    public Task DeleteAsync(string trackingNumber, CancellationToken cancellationToken) =>
        client.DeleteShipmentAsync(trackingNumber, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<ShipmentStatus, int>> CountByStatusAsync(CancellationToken cancellationToken)
    {
        // One page of one item per status: the API's totalCount is the count; the six calls run in parallel.
        var statuses = Enum.GetValues<ShipmentStatus>();
        var pages = await Task.WhenAll(statuses.Select(status =>
            client.ListShipmentsAsync(1, 1, status, null, cancellationToken))).ConfigureAwait(false);
        return statuses.Zip(pages).ToDictionary(pair => pair.First, pair => pair.Second.TotalCount);
    }
}
