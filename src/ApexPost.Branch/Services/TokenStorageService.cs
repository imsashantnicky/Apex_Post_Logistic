using System.Buffers.Text;
using System.Diagnostics;
using System.Text.Json;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>
/// The access and the refresh token in SecureStorage: encrypted with the Android Keystore, or with DPAPI on Windows.
/// Both are one entry, so they always belong together. SecureStorage can fail, for example when the key is gone after a
/// restore. Nothing here throws then: the tokens are removed and the user signs in again.
/// </summary>
/// <param name="storage">The secure storage.</param>
/// <param name="preferences">The plain settings, where a token of an older version is looked for.</param>
public sealed class TokenStorageService(ISecureStorage storage, IPreferences preferences)
{
    private const string TokensKey = "sign-in-tokens";
    private const string OldAccessTokenKey = "access-token";
    private const string OldRefreshTokenKey = "refresh-token";

    /// <summary>The kept tokens, or null when there are none or they can't be read.</summary>
    public async Task<SignInTokens?> GetAsync()
    {
        try
        {
            var json = await storage.GetAsync(TokensKey);
            return string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<SignInTokens>(json);
        }
        catch (Exception exception)
        {
            // Every platform throws its own exceptions here. Only the type is traced, never a stored value.
            Trace.TraceWarning($"The sign-in could not be read: {exception.GetType().Name}");
            Clear();
            return null;
        }
    }

    /// <summary>Keeps the tokens; false when the device can't, and then none are kept.</summary>
    /// <param name="tokens">The tokens of a sign-in or a refresh.</param>
    public async Task<bool> SaveAsync(SignInTokens tokens)
    {
        try
        {
            await storage.SetAsync(TokensKey, JsonSerializer.Serialize(tokens));
            return true;
        }
        catch (Exception exception)
        {
            Trace.TraceWarning($"The sign-in could not be kept: {exception.GetType().Name}");
            Clear();
            return false;
        }
    }

    /// <summary>Removes the tokens.</summary>
    public void Clear()
    {
        try
        {
            storage.Remove(TokensKey);
        }
        catch (Exception exception)
        {
            Trace.TraceWarning($"The sign-in could not be removed: {exception.GetType().Name}");
        }
    }

    /// <summary>
    /// Moves a token that an older version left in Preferences, which are not encrypted, and deletes it there. After
    /// the first start there is nothing left to move.
    /// </summary>
    public async Task MoveFromPreferencesAsync()
    {
        var accessToken = preferences.Get<string?>(OldAccessTokenKey, null);
        var refreshToken = preferences.Get<string?>(OldRefreshTokenKey, null);
        preferences.Remove(OldAccessTokenKey);
        preferences.Remove(OldRefreshTokenKey);
        if (accessToken is not null
            && ReadOldToken(accessToken, refreshToken) is { } tokens
            && await GetAsync() is null)
        {
            await SaveAsync(tokens);
        }
    }

#if DEBUG
    /// <summary>Makes the API refuse the access token, and if wanted the refresh token, as if they had expired.</summary>
    /// <param name="refreshTokenToo">Also ends the sign-in, instead of only the access token.</param>
    public async Task ExpireAsync(bool refreshTokenToo)
    {
        if (await GetAsync() is { } tokens)
        {
            await SaveAsync(tokens with
            {
                AccessToken = "expired",
                RefreshToken = refreshTokenToo ? "expired" : tokens.RefreshToken,
            });
        }
    }

#endif
    // The user and the expiry are in the middle part of the JWT. Text that is not a JWT is dropped.
    private static SignInTokens? ReadOldToken(string accessToken, string? refreshToken)
    {
        try
        {
            using var claims = JsonDocument.Parse(Base64Url.DecodeFromChars(accessToken.Split('.')[1]));
            return new SignInTokens(
                claims.RootElement.GetProperty("sub").GetString() ?? string.Empty,
                accessToken,
                refreshToken,
                DateTimeOffset.FromUnixTimeSeconds(claims.RootElement.GetProperty("exp").GetInt64()).UtcDateTime);
        }
        catch (Exception exception) when (exception is IndexOutOfRangeException or FormatException or JsonException
            or KeyNotFoundException or InvalidOperationException or ArgumentOutOfRangeException)
        {
            return null;
        }
    }
}
