using System.Security.Cryptography;
using System.Text;
using ApexPost.Api.Tests.Support;
using ApexPost.Application.Tracking;
using ApexPost.Infrastructure.Tracking;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace ApexPost.Api.Tests.Security;

/// <summary>The rules of a refresh token on a real database: once, for seven days, stored only as a hash.</summary>
[Trait("Category", "Integration")]
public sealed class RefreshTokenStoreTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly FakeTimeProvider _clock = new(ApiFactory.FixedNow);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_NewSignIn_StoresOnlyTheHash()
    {
        // Arrange
        var username = NewUsername();

        // Act
        var token = await RunAsync(store => store.CreateAsync(username, Ct));

        // Assert
        await using var database = factory.OpenTrackingDatabase();
        var row = await database.RefreshTokens.SingleAsync(record => record.Username == username, Ct);
        Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes(token.Value)), row.TokenHash);
        Assert.Equal(ApiFactory.FixedNow.UtcDateTime.AddDays(7), row.ExpiresAtUtc);
    }

    [Fact]
    public async Task Rotate_TokenUsedTwice_EndsTheWholeSignInButNoOther()
    {
        // Arrange
        var username = NewUsername();
        var first = await RunAsync(store => store.CreateAsync(username, Ct));
        var other = await RunAsync(store => store.CreateAsync(username, Ct));
        var second = await RunAsync(store => store.RotateAsync(first.Value, Ct));

        // Act
        var replayed = await RunAsync(store => store.RotateAsync(first.Value, Ct));

        // Assert
        Assert.NotNull(second);
        Assert.Null(replayed);
        Assert.Null(await RunAsync(store => store.RotateAsync(second.Value, Ct)));
        Assert.NotNull(await RunAsync(store => store.RotateAsync(other.Value, Ct)));
    }

    [Fact]
    public async Task Rotate_SameTokenAtTheSameTime_GivesAtMostOneNewToken()
    {
        // Arrange
        var first = await RunAsync(store => store.CreateAsync(NewUsername(), Ct));

        // Act
        var results = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => RunAsync(store => store.RotateAsync(first.Value, Ct))));

        // Assert
        Assert.Single(results, token => token is not null);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public async Task Rotate_AroundTheExpiry_WorksOnlyBeforeIt(int secondsFromExpiry, bool accepted)
    {
        // Arrange
        var first = await RunAsync(store => store.CreateAsync(NewUsername(), Ct));
        _clock.Advance(SqlRefreshTokenStore.Lifetime + TimeSpan.FromSeconds(secondsFromExpiry));

        // Act
        var next = await RunAsync(store => store.RotateAsync(first.Value, Ct));

        // Assert
        Assert.Equal(accepted, next is not null);
    }

    [Fact]
    public async Task Create_ExpiredTokensExist_DeletesThem()
    {
        // Arrange
        var username = NewUsername();
        await RunAsync(store => store.CreateAsync(username, Ct));
        _clock.Advance(SqlRefreshTokenStore.Lifetime);

        // Act
        await RunAsync(store => store.CreateAsync(NewUsername(), Ct));

        // Assert
        await using var database = factory.OpenTrackingDatabase();
        Assert.False(await database.RefreshTokens.AnyAsync(record => record.Username == username, Ct));
    }

    private static string NewUsername() => $"user-{Guid.NewGuid():N}";

    /// <summary>Every call gets its own context, as every request does.</summary>
    private async Task<T> RunAsync<T>(Func<IRefreshTokenStore, Task<T>> call)
    {
        await using var database = factory.OpenTrackingDatabase();
        return await call(new SqlRefreshTokenStore(database, _clock));
    }
}
