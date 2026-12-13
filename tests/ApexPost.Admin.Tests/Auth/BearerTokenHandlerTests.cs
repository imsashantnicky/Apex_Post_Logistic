using System.Net;
using ApexPost.Admin.Auth;
using ApexPost.Admin.Tests.Support;
using Microsoft.Extensions.Time.Testing;

namespace ApexPost.Admin.Tests.Auth;

/// <summary>
/// The bearer handler: it adds the circuit's token, never sends a missing or nearly expired one, and ends the
/// session on a 401 from the API (the layout then redirects, see <see cref="Components.SessionExpiryTests"/>).
/// </summary>
[Trait("Category", "Unit")]
public sealed class BearerTokenHandlerTests : IDisposable
{
    private readonly FakeTimeProvider _clock = new(TestJwt.Now);
    private readonly RecordingHandler _api = new();
    private readonly AdminSession _session;
    private readonly HttpClient _client;
    private int _expired;

    public BearerTokenHandlerTests()
    {
        _session = new AdminSession(_clock);
        _session.Expired += () => _expired++;
        _client = new HttpClient(new BearerTokenHandler(_session) { InnerHandler = _api })
        {
            BaseAddress = new Uri("https://api.apexpost.test/"),
        };
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SendAsync_ActiveSession_AttachesTheBearerToken()
    {
        // Arrange
        var token = TestJwt.Create(TimeSpan.FromMinutes(30));
        _session.SignIn(token);

        // Act
        using var response = await _client.GetAsync(new Uri("api/v2/shipments", UriKind.Relative), Ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"Bearer {token}", _api.Authorization);
        Assert.Equal(0, _expired);
    }

    [Fact]
    public async Task SendAsync_ApiAnswers401_EndsTheSessionAndRaisesExpired()
    {
        // Arrange
        _session.SignIn(TestJwt.Create(TimeSpan.FromMinutes(30)));
        _api.Answer = HttpStatusCode.Unauthorized;

        // Act
        using var response = await _client.GetAsync(new Uri("api/v2/shipments", UriKind.Relative), Ct);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(_session.IsActive);
        Assert.Null(_session.AccessToken);
        Assert.Equal(1, _expired);
    }

    [Theory]
    [InlineData(59)]
    [InlineData(0)]
    [InlineData(-300)]
    public async Task SendAsync_TokenWithinOneMinuteOfExpiry_IsNotSentAndEndsTheSession(int secondsLeft)
    {
        // Arrange
        _session.SignIn(TestJwt.Create(TimeSpan.FromSeconds(secondsLeft)));

        // Act
        using var response = await _client.GetAsync(new Uri("api/v2/shipments", UriKind.Relative), Ct);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, _api.Calls);
        Assert.Equal(1, _expired);
    }

    [Fact]
    public async Task SendAsync_TokenWithMoreThanOneMinuteLeft_IsSent()
    {
        // Arrange
        _session.SignIn(TestJwt.Create(TimeSpan.FromSeconds(61)));

        // Act
        using var response = await _client.GetAsync(new Uri("api/v2/shipments", UriKind.Relative), Ct);

        // Assert
        Assert.Equal(1, _api.Calls);
        Assert.Equal(0, _expired);
    }

    [Fact]
    public void SignIn_TextThatIsNotAJwt_KeepsNothing()
    {
        // Arrange
        // Act
        var signedIn = _session.SignIn("not-a-token");

        // Assert
        Assert.False(signedIn);
        Assert.Null(_session.AccessToken);
    }

    public void Dispose() => _client.Dispose();

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public HttpStatusCode Answer { get; set; } = HttpStatusCode.OK;

        public string? Authorization { get; private set; }

        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Calls++;
            Authorization = request.Headers.Authorization?.ToString();
            return Task.FromResult(new HttpResponseMessage(Answer));
        }
    }
}
