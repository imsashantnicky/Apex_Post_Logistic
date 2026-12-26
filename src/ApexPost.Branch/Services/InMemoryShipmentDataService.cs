using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>
/// The Week 7 stand-in for the API: sample shipments in memory, with the same shapes, paging, filters and errors. The
/// rules here only imitate the API's answers; in Week 8 the API decides. All calls come from the UI thread.
/// </summary>
public sealed class InMemoryShipmentDataService : IShipmentDataService
{
    /// <summary>The one user name that can sign in to the sample data.</summary>
    public const string SampleUserName = "branch.demo";

    /// <summary>The password of <see cref="SampleUserName"/>: sample data, not a credential of the API.</summary>
    public const string SamplePassword = "sample-data-only";

    private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan SessionLength = TimeSpan.FromMinutes(30);

    private readonly SessionContext _session;
    private readonly Dictionary<string, List<ScanResponse>> _scans = [];
    private readonly SortedDictionary<string, ShipmentResponse> _shipments = new(StringComparer.Ordinal);

    /// <summary>Loads the sample shipments.</summary>
    /// <param name="session">Holds the signed-in user.</param>
    public InMemoryShipmentDataService(SessionContext session)
    {
        _session = session;
        foreach (var shipment in SampleShipments.Build(_scans))
        {
            _shipments.Add(shipment.TrackingNumber, shipment);
        }
    }

    /// <inheritdoc />
    public event EventHandler? SessionExpired;

    /// <inheritdoc />
    public async Task<UserSession> SignInAsync(
        string userName,
        string password,
        CancellationToken cancellationToken = default)
    {
        await Task.Delay(Delay, cancellationToken);
        if (userName != SampleUserName || password != SamplePassword)
        {
            throw Failed(ApiErrorKind.Unauthorized, "The user name or password is not correct.");
        }

        var user = new UserSession(userName, DateTime.UtcNow + SessionLength);
        _session.Start(user, accessToken: "sample-token");
        return user;
    }

#if DEBUG
    /// <inheritdoc />
    /// <remarks>The sample data has no roles, so only the live API answers 403.</remarks>
    public Task<UserSession> SignInAsTestCourierAsync(CancellationToken cancellationToken = default) =>
        SignInAsync(SampleUserName, SamplePassword, cancellationToken);

#endif
    /// <inheritdoc />
    public void SignOut() => _session.Clear();

    /// <inheritdoc />
    public Task<DashboardSummary> GetDashboardAsync(CancellationToken cancellationToken = default) =>
        DashboardCounter.CountAsync(this, cancellationToken);

    /// <inheritdoc />
    public async Task<PagedResponseOfShipmentResponse> ListShipmentsAsync(
        ShipmentQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        await EnterAsync(cancellationToken);
        ShipmentValidation.Check(query);

        var city = query.City?.Trim();
        var matches = _shipments.Values
            .Where(shipment => query.Status is null || shipment.Status == query.Status)
            .Where(shipment => string.IsNullOrEmpty(city)
                || shipment.Recipient.City.Equals(city, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var totalPages = (matches.Count + query.PageSize - 1) / query.PageSize;
        return new PagedResponseOfShipmentResponse
        {
            Items = matches.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = matches.Count,
            TotalPages = totalPages,
            HasNext = query.Page < totalPages,
        };
    }

    /// <inheritdoc />
    public async Task<ShipmentResponse> GetShipmentAsync(
        string trackingNumber,
        CancellationToken cancellationToken = default)
    {
        await EnterAsync(cancellationToken);
        return Find(trackingNumber);
    }

    /// <inheritdoc />
    public async Task<ICollection<ScanResponse>> GetScansAsync(
        string trackingNumber,
        CancellationToken cancellationToken = default)
    {
        await EnterAsync(cancellationToken);
        Find(trackingNumber);
        return _scans.TryGetValue(trackingNumber, out var scans) ? [.. scans] : [];
    }

    /// <inheritdoc />
    public async Task<ShipmentResponse> CreateShipmentAsync(
        CreateShipmentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await EnterAsync(cancellationToken);
        ShipmentValidation.Check(request);
        if (_shipments.ContainsKey(request.TrackingNumber))
        {
            throw Failed(ApiErrorKind.Conflict, $"Shipment {request.TrackingNumber} already exists.");
        }

        return _shipments[request.TrackingNumber] = new ShipmentResponse
        {
            TrackingNumber = request.TrackingNumber,
            Recipient = RecipientOf(request.Recipient!),
            WeightKg = request.WeightKg!.Value,
            Status = ShipmentStatus.Created,
            CreatedAtUtc = DateTime.UtcNow,
            Version = 1,
        };
    }

    /// <inheritdoc />
    public async Task<ShipmentResponse> UpdateShipmentAsync(
        string trackingNumber,
        UpdateShipmentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await EnterAsync(cancellationToken);
        ShipmentValidation.Check(request);
        var shipment = Find(trackingNumber);
        if (IsFinal(shipment.Status))
        {
            throw Failed(
                ApiErrorKind.Conflict,
                $"Shipment {trackingNumber} is {shipment.Status} and can no longer change.");
        }

        return Replace(shipment, RecipientOf(request.Recipient!), request.WeightKg!.Value, shipment.Status);
    }

    /// <inheritdoc />
    public async Task<ShipmentResponse> ChangeStatusAsync(
        string trackingNumber,
        ShipmentStatus status,
        CancellationToken cancellationToken = default)
    {
        await EnterAsync(cancellationToken);
        var shipment = Find(trackingNumber);
        if (IsFinal(shipment.Status) || status <= shipment.Status)
        {
            throw Failed(
                ApiErrorKind.Conflict,
                $"Shipment {trackingNumber} cannot move from {shipment.Status} to {status}; " +
                "a shipment only moves forward.");
        }

        return Replace(shipment, shipment.Recipient, shipment.WeightKg, status);
    }

    /// <inheritdoc />
    public async Task DeleteShipmentAsync(string trackingNumber, CancellationToken cancellationToken = default)
    {
        await EnterAsync(cancellationToken);
        var shipment = Find(trackingNumber);
        if (shipment.Status != ShipmentStatus.Created)
        {
            throw Failed(
                ApiErrorKind.Conflict,
                $"Shipment {trackingNumber} is {shipment.Status}; only a Created shipment can be deleted.");
        }

        _shipments.Remove(trackingNumber);
        _scans.Remove(trackingNumber);
    }

    private static bool IsFinal(ShipmentStatus status) => status is ShipmentStatus.Delivered or ShipmentStatus.Failed;

    private static ApexApiException Failed(ApiErrorKind kind, string message) => new(new ApiError(kind, message));

    private static RecipientResponse RecipientOf(RecipientRequest request) => new()
    {
        Name = request.Name.Trim(),
        Phone = request.Phone.Trim(),
        Address = request.Address.Trim(),
        City = request.City.Trim(),
    };

    // Every call takes a moment, so the busy state is visible, and needs a live session, like a call to the API.
    private async Task EnterAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(Delay, cancellationToken);
        if (!_session.IsActive)
        {
            // Only the first call of an ended session reports it, also when several calls run at once.
            var wasSignedIn = _session.User is not null;
            _session.Clear();
            if (wasSignedIn)
            {
                SessionExpired?.Invoke(this, EventArgs.Empty);
            }

            throw new ApexApiException(ApiError.Of(ApiErrorKind.Unauthorized));
        }
    }

    private ShipmentResponse Find(string trackingNumber) =>
        _shipments.TryGetValue(trackingNumber, out var shipment)
            ? shipment
            : throw new ApexApiException(ApiError.Of(ApiErrorKind.NotFound));

    // A changed shipment is a new object, as it is after an API call; a page keeps showing the one it was given.
    private ShipmentResponse Replace(
        ShipmentResponse old,
        RecipientResponse recipient,
        double weightKg,
        ShipmentStatus status) => _shipments[old.TrackingNumber] = new ShipmentResponse
        {
            TrackingNumber = old.TrackingNumber,
            Recipient = recipient,
            WeightKg = weightKg,
            Status = status,
            LatestScan = old.LatestScan,
            CreatedAtUtc = old.CreatedAtUtc,
            Version = old.Version + 1,
        };
}
