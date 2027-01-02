using ApexPost.Application.DTOs;
using ApexPost.Domain.Tracking;

namespace ApexPost.Application.Tracking;

/// <summary>
/// Decorator that wraps the two scan-upload use cases in the <see cref="ScanTelemetry"/> span and counter. Every
/// other call goes straight to the inner service, so the business rules stay in <see cref="ShipmentTrackingService"/>
/// and its tests need no telemetry. Registered by the host in front of the real service.
/// </summary>
/// <param name="inner">The real tracking service.</param>
/// <param name="telemetry">The scan span and counter.</param>
public sealed class InstrumentedShipmentTrackingService(IShipmentTrackingService inner, ScanTelemetry telemetry)
    : IShipmentTrackingService
{
    /// <inheritdoc />
    public Task<PagedResult<ShipmentView>> ListAsync(
        int page,
        int pageSize,
        ShipmentStatus? status,
        string? city,
        CancellationToken cancellationToken) =>
        inner.ListAsync(page, pageSize, status, city, cancellationToken);

    /// <inheritdoc />
    public Task<ShipmentView> GetAsync(string trackingNumber, CancellationToken cancellationToken) =>
        inner.GetAsync(trackingNumber, cancellationToken);

    /// <inheritdoc />
    public Task<ShipmentView> CreateAsync(
        string trackingNumber,
        ShipmentCommand command,
        CancellationToken cancellationToken) =>
        inner.CreateAsync(trackingNumber, command, cancellationToken);

    /// <inheritdoc />
    public Task<ShipmentView> ReplaceAsync(
        string trackingNumber,
        ShipmentCommand command,
        CancellationToken cancellationToken) =>
        inner.ReplaceAsync(trackingNumber, command, cancellationToken);

    /// <inheritdoc />
    public Task<ShipmentView> ReplaceAsync(
        string trackingNumber,
        ShipmentCommand command,
        int? expectedVersion,
        CancellationToken cancellationToken) =>
        inner.ReplaceAsync(trackingNumber, command, expectedVersion, cancellationToken);

    /// <inheritdoc />
    public Task<ShipmentView> ChangeStatusAsync(
        string trackingNumber,
        ShipmentStatus status,
        CancellationToken cancellationToken) =>
        inner.ChangeStatusAsync(trackingNumber, status, cancellationToken);

    /// <inheritdoc />
    public Task<ShipmentView> ChangeStatusAsync(
        string trackingNumber,
        ShipmentStatus status,
        int? expectedVersion,
        CancellationToken cancellationToken) =>
        inner.ChangeStatusAsync(trackingNumber, status, expectedVersion, cancellationToken);

    /// <inheritdoc />
    public Task DeleteAsync(string trackingNumber, CancellationToken cancellationToken) =>
        inner.DeleteAsync(trackingNumber, cancellationToken);

    /// <inheritdoc />
    public Task<ScanUploadResult> UploadScansAsync(
        IReadOnlyList<ScanUpload> scans,
        CancellationToken cancellationToken) =>
        MeasureAsync(scans, () => inner.UploadScansAsync(scans, cancellationToken));

    /// <inheritdoc />
    public Task<ScanUploadResult> UploadShipmentScansAsync(
        string trackingNumber,
        IReadOnlyList<ScanUpload> scans,
        CancellationToken cancellationToken) =>
        MeasureAsync(scans, () => inner.UploadShipmentScansAsync(trackingNumber, scans, cancellationToken));

    /// <inheritdoc />
    public Task<IReadOnlyList<ScanView>> GetScansAsync(string trackingNumber, CancellationToken cancellationToken) =>
        inner.GetScansAsync(trackingNumber, cancellationToken);

    private async Task<ScanUploadResult> MeasureAsync(
        IReadOnlyList<ScanUpload>? scans,
        Func<Task<ScanUploadResult>> upload)
    {
        var batchSize = scans?.Count ?? 0;
        using var activity = ScanTelemetry.StartUpload(batchSize);
        try
        {
            var result = await upload().ConfigureAwait(false);
            telemetry.RecordAnswered(activity, batchSize, result);
            return result;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            telemetry.RecordFailed(activity, batchSize, exception);
            throw;
        }
    }
}
