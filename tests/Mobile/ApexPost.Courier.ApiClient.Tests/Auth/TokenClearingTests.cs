using System.Net;
using System.Net.Http.Headers;
using ApexPost.Courier.ApiClient.Auth;
using ApexPost.Courier.ApiClient.Tests.Support;

namespace ApexPost.Courier.ApiClient.Tests.Auth;

/// <summary>
/// MOBILE-SECURITY.md M-4: a 401 for the stored token clears it on every call path (lookups, not only sync), so the
/// app asks the courier to sign in again instead of sending a dead token. Other answers and caller-set headers keep
/// the stored token. Uses an in-memory token store instead of SecureStorage.
/// </summary>
[Trait("Category", "Unit")]
public sealed class TokenClearingTests
{
    private const string Token = "eyJhbGciOiJIUzI1NiJ9.fake.signature";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetShipment_ApiAnswers401ForTheStoredToken_ClearsTheStoredToken()
    {
        // Arrange
        var store = new InMemoryTokenStore(Token);
        var client = ClientAnswering(HttpStatusCode.Unauthorized, store, out _);

        // Act
        await client.GetShipmentAsync("APX-20000005", Ct);

        // Assert
        Assert.Null(store.Token);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task GetShipment_ApiAnswersAnythingButA401_KeepsTheStoredToken(HttpStatusCode status)
    {
        // Arrange
        var store = new InMemoryTokenStore(Token);
        var client = ClientAnswering(status, store, out _);

        // Act
        await client.GetShipmentAsync("APX-20000005", Ct);

        // Assert
        Assert.Equal(Token, store.Token);
    }

    [Fact]
    public async Task SendAsync_401ForAHeaderTheCallerSet_KeepsTheStoredToken()
    {
        // Arrange
        var store = new InMemoryTokenStore(Token);
        var inner = FakeHttpMessageHandler.Returning(HttpStatusCode.Unauthorized, null, SampleJson.Json);
        using var http = new HttpClient(new AuthHeaderHandler(store) { InnerHandler = inner });
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.apexpost.test/api/v2/shipments");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "one-off-token");

        // Act
        using var response = await http.SendAsync(request, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(Token, store.Token);
    }

    private static ApexApiClient ClientAnswering(
        HttpStatusCode status,
        IAccessTokenStore store,
        out FakeHttpMessageHandler inner)
    {
        inner = FakeHttpMessageHandler.Returning(
            status,
            status == HttpStatusCode.OK ? SampleJson.Shipment : null,
            SampleJson.Json);
        return ClientFactory.Create(new AuthHeaderHandler(store) { InnerHandler = inner });
    }
}
