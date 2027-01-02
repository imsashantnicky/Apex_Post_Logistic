using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>The live ApexPost API. Every shipment and scan call goes through the Week 4 typed client.</summary>
public sealed class ApiShipmentDataService : IShipmentDataService, IOutboxApi, IDisposable
{
    private const string SignInRoute = "dev/admin-token";
    private const string RevokeRoute = "dev/refresh-token/revoke";
#if DEBUG
    private const string CourierSignInRoute = "dev/token";
    private const string TestCourierId = "CR-101";
#endif

    private const string IdempotencyKeyHeader = "Idempotency-Key";
    private const string DeviceIdHeader = "X-Device-Id";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private readonly SessionContext _session;
    private readonly TokenStorageService _tokens;
    private readonly DeviceIdService _device;
    private readonly AuthTokenHandler _handler;
    private readonly HttpClient _http;
    private readonly ApexPostApiClient _client;

    /// <summary>Creates the one HttpClient of the app and the typed client on top of it.</summary>
    /// <param name="session">Holds the signed-in user.</param>
    /// <param name="tokens">Keeps the tokens.</param>
    /// <param name="device">The id that goes with the changes of the outbox.</param>
    public ApiShipmentDataService(SessionContext session, TokenStorageService tokens, DeviceIdService device)
    {
        _session = session;
        _tokens = tokens;
        _device = device;
        _handler = new AuthTokenHandler(tokens, new HttpClientHandler());
        _http = CreateHttpClient();
        _client = new ApexPostApiClient(_http);
    }

    /// <inheritdoc />
    public event EventHandler? SessionExpired;

    /// <inheritdoc />
    /// <remarks>
    /// Not a call of the typed client: the endpoint exists in Development only, so the contract leaves it out.
    /// </remarks>
    public Task<UserSession> SignInAsync(
        string userName,
        string password,
        CancellationToken cancellationToken = default) =>
        PostSignInAsync(
            SignInRoute,
            new SignInRequest(userName, password, IncludeRefreshToken: true),
            userName,
            cancellationToken);

#if DEBUG
    /// <inheritdoc />
    public Task<UserSession> SignInAsTestCourierAsync(CancellationToken cancellationToken = default) =>
        PostSignInAsync(
            CourierSignInRoute,
            new CourierSignInRequest(TestCourierId),
            TestCourierId,
            cancellationToken);

#endif

    /// <inheritdoc />
    public void SignOut() => _ = SignOutAsync();

    /// <inheritdoc />
    public Task<DashboardSummary> GetDashboardAsync(CancellationToken cancellationToken = default) =>
        DashboardCounter.CountAsync(this, cancellationToken);

    /// <inheritdoc />
    public Task<PagedResponseOfShipmentResponse> ListShipmentsAsync(
        ShipmentQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var city = string.IsNullOrWhiteSpace(query.City) ? null : query.City;
        return CallAsync(
            () => _client.ListShipmentsAsync(query.Page, query.PageSize, query.Status, city, cancellationToken),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<ShipmentResponse> GetShipmentAsync(
        string trackingNumber,
        CancellationToken cancellationToken = default) =>
        CallAsync(() => _client.GetShipmentAsync(trackingNumber, cancellationToken), cancellationToken);

    /// <inheritdoc />
    public Task<ICollection<ScanResponse>> GetScansAsync(
        string trackingNumber,
        CancellationToken cancellationToken = default) =>
        CallAsync(() => _client.GetScansAsync(trackingNumber, cancellationToken), cancellationToken);

    /// <inheritdoc />
    public Task<ShipmentResponse> CreateShipmentAsync(
        CreateShipmentRequest request,
        CancellationToken cancellationToken = default) =>
        CallAsync(() => _client.CreateShipmentAsync(request, cancellationToken), cancellationToken);

    /// <inheritdoc />
    public Task<ShipmentResponse> UpdateShipmentAsync(
        string trackingNumber,
        UpdateShipmentRequest request,
        CancellationToken cancellationToken = default) =>
        CallAsync(() => _client.ReplaceShipmentAsync(trackingNumber, request, cancellationToken), cancellationToken);

    /// <inheritdoc />
    public Task DeleteShipmentAsync(string trackingNumber, CancellationToken cancellationToken = default) =>
        CallAsync(
            async () =>
            {
                await _client.DeleteShipmentAsync(trackingNumber, cancellationToken);
                return true;
            },
            cancellationToken);

    /// <inheritdoc />
    /// <remarks>
    /// The typed client has no parameters for headers, so each change gets a client of its own. They share the handler
    /// and with it the connections and the token refresh.
    /// </remarks>
    public async Task<ShipmentResponse?> SendAsync(OutboxEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        using var http = CreateHttpClient();
        http.DefaultRequestHeaders.Add(IdempotencyKeyHeader, entry.Id.ToString());
        http.DefaultRequestHeaders.Add(DeviceIdHeader, _device.Id.ToString());
        var client = new ApexPostApiClient(http);
        try
        {
            return await CallAsync(() => SendAsync(client, entry, cancellationToken), cancellationToken);
        }
        catch (ApexApiException exception) when (exception.Error is { Kind: ApiErrorKind.Conflict, Current: null })
        {
            // Not a version conflict but, for example, a number that exists: the answer doesn't have the shipment.
            var current = await TryGetShipmentAsync(entry.TrackingNumber, cancellationToken);
            throw new ApexApiException(exception.Error with { Current = current }, exception);
        }
    }

    /// <summary>Releases the HttpClient and its handler.</summary>
    public void Dispose()
    {
        _http.Dispose();
        _handler.Dispose();
    }

    private static async Task<ShipmentResponse?> SendAsync(
        ApexPostApiClient client,
        OutboxEntry entry,
        CancellationToken cancellationToken)
    {
        switch (entry.Operation)
        {
            case OutboxOperation.CreateShipment:
                return await client.CreateShipmentAsync(entry.Read<CreateShipmentRequest>(), cancellationToken);
            case OutboxOperation.ChangeStatus:
                return await client.ChangeShipmentStatusAsync(
                    entry.TrackingNumber,
                    entry.Read<UpdateStatusRequest>(),
                    cancellationToken);
            default:
                await client.CreateIntakeAsync(entry.Read<CreateIntakeRequest>(), cancellationToken);
                return null;
        }
    }

    // A request that never got an answer: no connection, or no answer in time. A cancelled call is not an error.
    private static async Task<T> ReachAsync<T>(Func<Task<T>> call, CancellationToken cancellationToken)
    {
        try
        {
            return await call();
        }
        catch (Exception exception) when (exception is HttpRequestException or WebException or IOException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new ApexApiException(ApiError.Of(ApiErrorKind.Network), exception);
        }
    }

    private HttpClient CreateHttpClient() => new(_handler, disposeHandler: false)
    {
        BaseAddress = ApiSettings.BaseUri,
        Timeout = Timeout,
    };

    private async Task<ShipmentResponse?> TryGetShipmentAsync(
        string trackingNumber,
        CancellationToken cancellationToken)
    {
        try
        {
            return await GetShipmentAsync(trackingNumber, cancellationToken);
        }
        catch (ApexApiException)
        {
            return null;
        }
    }

    private async Task<UserSession> PostSignInAsync<TRequest>(
        string route,
        TRequest request,
        string userName,
        CancellationToken cancellationToken)
    {
        using var response = await ReachAsync(
            () => _http.PostAsJsonAsync(route, request, cancellationToken),
            cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new ApexApiException(response.StatusCode == HttpStatusCode.Unauthorized
                ? new ApiError(ApiErrorKind.Unauthorized, "Wrong user name or password")
                : ApiError.Of(ApiErrorMapper.KindOf(response.StatusCode)));
        }

        var answer = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken)
            ?? throw new ApexApiException(ApiError.Of(ApiErrorKind.Unknown));
        var tokens = answer.ToTokens(userName);

        // A failed save removes the damaged entry, so the second attempt usually works.
        if (!await _tokens.SaveAsync(tokens) && !await _tokens.SaveAsync(tokens))
        {
            throw new ApexApiException(
                new ApiError(ApiErrorKind.Unknown, "This device can't keep the sign-in safely. Restart it and try again."));
        }

        var user = new UserSession(userName, tokens.EndsAtUtc);
        _session.Start(user);
        return user;
    }

    // The device forgets the tokens first. Telling the API is a bonus that nobody waits for: without a connection the
    // refresh token stays valid there until it expires.
    private async Task SignOutAsync()
    {
        _session.Clear();
        var refreshToken = (await _tokens.GetAsync())?.RefreshToken;
        _tokens.Clear();
        if (refreshToken is null)
        {
            return;
        }

        try
        {
            using var response = await _http.PostAsJsonAsync(RevokeRoute, new { refreshToken });
        }
        catch (Exception exception) when (exception is HttpRequestException or WebException
            or OperationCanceledException or ObjectDisposedException)
        {
            Trace.TraceWarning($"The API was not told about the sign-out: {exception.GetType().Name}");
        }
    }

    private async Task<T> CallAsync<T>(Func<Task<T>> call, CancellationToken cancellationToken)
    {
        try
        {
            return await ReachAsync(call, cancellationToken);
        }
        catch (ApiException exception)
        {
            if (exception.StatusCode == (int)HttpStatusCode.Unauthorized)
            {
                EndSession();
            }

            throw new ApexApiException(ApiErrorMapper.Map(exception), exception);
        }
    }

    // Several calls can get a 401 at the same time (the dashboard); only the first one reports it.
    private void EndSession()
    {
        if (_session.User is not null)
        {
            _session.Clear();
            _tokens.Clear();
            SessionExpired?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed record SignInRequest(string Username, string Password, bool IncludeRefreshToken);

#if DEBUG
    private sealed record CourierSignInRequest(string CourierId);
#endif
}
