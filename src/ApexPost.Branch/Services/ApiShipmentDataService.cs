using System.Net;
using System.Net.Http.Json;
using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>The live ApexPost API. Every shipment and scan call goes through the Week 4 typed client.</summary>
public sealed class ApiShipmentDataService : IShipmentDataService, IDisposable
{
    private const string SignInRoute = "dev/admin-token";
#if DEBUG
    private const string CourierSignInRoute = "dev/token";
    private const string TestCourierId = "CR-101";
#endif

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private readonly SessionContext _session;
    private readonly HttpClient _http;
    private readonly ApexPostApiClient _client;

    /// <summary>Creates the one HttpClient of the app and the typed client on top of it.</summary>
    /// <param name="session">Holds the signed-in user and the token.</param>
    public ApiShipmentDataService(SessionContext session)
    {
        _session = session;
        _http = new HttpClient(new AuthHeaderHandler(session))
        {
            BaseAddress = new Uri(ApiSettings.BaseAddress),
            Timeout = Timeout,
        };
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
        PostSignInAsync(SignInRoute, new SignInRequest(userName, password), userName, cancellationToken);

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
    public void SignOut() => _session.Clear();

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
    public Task<ShipmentResponse> ChangeStatusAsync(
        string trackingNumber,
        ShipmentStatus status,
        CancellationToken cancellationToken = default)
    {
        var request = new UpdateStatusRequest { Status = status };
        return CallAsync(
            () => _client.ChangeShipmentStatusAsync(trackingNumber, request, cancellationToken),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteShipmentAsync(string trackingNumber, CancellationToken cancellationToken = default) =>
        CallAsync(
            async () =>
            {
                await _client.DeleteShipmentAsync(trackingNumber, cancellationToken);
                return true;
            },
            cancellationToken);

    /// <summary>Releases the HttpClient.</summary>
    public void Dispose() => _http.Dispose();

    // A request that never got an answer: no connection, or no answer in time. A cancelled call is not an error.
    private static async Task<T> ReachAsync<T>(Func<Task<T>> call, CancellationToken cancellationToken)
    {
        try
        {
            return await call();
        }
        catch (Exception exception) when (exception is HttpRequestException or WebException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new ApexApiException(ApiError.Of(ApiErrorKind.Network), exception);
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

        var token = await response.Content.ReadFromJsonAsync<SignInResponse>(cancellationToken)
            ?? throw new ApexApiException(ApiError.Of(ApiErrorKind.Unknown));
        var user = new UserSession(userName, token.ExpiresAtUtc);
        _session.Start(user, token.AccessToken);
        return user;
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
            SessionExpired?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed record SignInRequest(string Username, string Password);

#if DEBUG
    private sealed record CourierSignInRequest(string CourierId);

#endif
    private sealed record SignInResponse(string AccessToken, DateTime ExpiresAtUtc);
}
