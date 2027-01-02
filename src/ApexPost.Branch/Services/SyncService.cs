using System.Diagnostics;
using ApexPost.Branch.Data;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>
/// Sends the outbox: the oldest change first, one at a time. It starts when the internet connection returns, when the
/// app is resumed or somebody signs in, after a change was saved, at the time of the next attempt, and on request.
/// Nobody signed in, or a sign-in that ended with a 401, means that it waits for the next sign-in.
/// </summary>
/// <param name="outbox">The waiting changes.</param>
/// <param name="api">Sends them.</param>
/// <param name="session">Who is signed in.</param>
/// <param name="connectivity">Whether the device has internet.</param>
public sealed class SyncService(
    IOutboxRepository outbox,
    IOutboxApi api,
    SessionContext session,
    IConnectivity connectivity) : IDisposable
{
    private static readonly TimeSpan LongestDelay = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ShortestDelay = TimeSpan.FromSeconds(1);

    private readonly SemaphoreSlim _sending = new(1, 1);
    private Timer? _nextAttempt;

    /// <summary>Whether the device has internet.</summary>
    public bool IsOnline => connectivity.NetworkAccess == NetworkAccess.Internet;

    /// <summary>The wait after a failed attempt: 2, 4, 8 seconds and so on, up to 5 minutes.</summary>
    /// <param name="attempts">How often it failed, at least once.</param>
    public static TimeSpan DelayAfter(int attempts)
    {
        var seconds = Math.Pow(2, attempts);
        return seconds < LongestDelay.TotalSeconds ? TimeSpan.FromSeconds(seconds) : LongestDelay;
    }

    /// <summary>Follows the connection of the device from now on.</summary>
    public void Start()
    {
        _nextAttempt ??= new Timer(_ => _ = SendAsync(isForced: false));
        connectivity.ConnectivityChanged += OnConnectivityChanged;
    }

    /// <summary>
    /// Sends what waits. Calls at the same time run one after the other, so no change is ever sent twice at once. It
    /// never throws; how each attempt ended is in the outbox.
    /// </summary>
    /// <param name="isForced">Also sends a change whose next attempt is not due yet.</param>
    public async Task SendAsync(bool isForced)
    {
        await _sending.WaitAsync();
        try
        {
            await SendWaitingAsync(isForced);
            await PlanNextAttemptAsync();
        }
        catch (Exception exception)
        {
            // The entries are still there; the next start tries again.
            Trace.TraceWarning($"Sending the changes stopped: {exception.GetType().Name}");
        }
        finally
        {
            _sending.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        connectivity.ConnectivityChanged -= OnConnectivityChanged;
        _nextAttempt?.Dispose();
        _sending.Dispose();
    }

    private static IEnumerable<OutboxEntry> ReadyOf(IReadOnlyList<OutboxEntry> entries) => entries
        .Where((entry, index) => entry.State == OutboxState.Waiting
            && !entries.Take(index).Any(earlier => earlier.Blocks(entry)));

    private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
    {
        if (e.NetworkAccess == NetworkAccess.Internet)
        {
            _ = SendAsync(isForced: true);
        }
    }

    // Reads the outbox again after each change, because an answer can alter the next one and new ones can arrive.
    private async Task SendWaitingAsync(bool isForced)
    {
        var tried = new HashSet<Guid>();
        while (await FindNextAsync(isForced, tried) is { } entry)
        {
            tried.Add(entry.Id);
            if (!await SendOneAsync(entry))
            {
                return;
            }
        }
    }

    private async Task<OutboxEntry?> FindNextAsync(bool isForced, HashSet<Guid> tried)
    {
        if (!IsOnline || session.User is not { } user)
        {
            return null;
        }

        var now = DateTime.UtcNow;
        return ReadyOf(await outbox.GetAllAsync(user.UserName)).FirstOrDefault(entry =>
            !tried.Contains(entry.Id)
            && (isForced || entry.NextAttemptAtUtc is null || entry.NextAttemptAtUtc <= now));
    }

    // Returns whether the next change can be sent. The entry goes after the answer: when the app stops in between, the
    // same key is sent again and the API repeats its first answer.
    private async Task<bool> SendOneAsync(OutboxEntry entry)
    {
        try
        {
            var answer = await api.SendAsync(entry);
            await outbox.CompleteAsync(entry, answer is null ? null : CachedShipment.From(answer, DateTime.UtcNow));
            return true;
        }
        catch (ApexApiException exception)
        {
            return await KeepFailureAsync(entry, exception.Error);
        }
    }

    private async Task<bool> KeepFailureAsync(OutboxEntry entry, ApiError error)
    {
        switch (error.Kind)
        {
            case ApiErrorKind.Unauthorized:
                return false;
            case ApiErrorKind.Network or ApiErrorKind.TooManyRequests or ApiErrorKind.Server:
                var attempts = entry.Attempts + 1;
                await outbox.UpdateAsync(entry with
                {
                    Attempts = attempts,
                    LastError = error,
                    NextAttemptAtUtc = DateTime.UtcNow + DelayAfter(attempts),
                });
                return error.Kind == ApiErrorKind.Server;
            case ApiErrorKind.Conflict:
                await outbox.UpdateAsync(entry with
                {
                    State = OutboxState.Conflict,
                    Attempts = entry.Attempts + 1,
                    LastError = error,
                    NextAttemptAtUtc = null,
                    ServerShipment = error.Current is { } current
                        ? CachedShipment.From(current, DateTime.UtcNow)
                        : null,
                });
                return true;
            default:
                await outbox.UpdateAsync(entry with
                {
                    State = OutboxState.Failed,
                    Attempts = entry.Attempts + 1,
                    LastError = error,
                    NextAttemptAtUtc = null,
                });
                return true;
        }
    }

    // Without a connection or a user there is nothing to plan: their return starts the sending.
    private async Task PlanNextAttemptAsync()
    {
        if (!IsOnline || session.User is not { } user)
        {
            return;
        }

        var next = ReadyOf(await outbox.GetAllAsync(user.UserName)).Min(entry => entry.NextAttemptAtUtc);
        if (next is { } time)
        {
            var delay = time - DateTime.UtcNow;
            _nextAttempt?.Change(delay > ShortestDelay ? delay : ShortestDelay, Timeout.InfiniteTimeSpan);
        }
    }
}
