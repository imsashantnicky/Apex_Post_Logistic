using System.Collections.Frozen;
using System.Reflection;
using ApexPost.Application.Abstractions;

namespace ApexPost.Observability.Logging;

/// <summary>
/// Decides which log properties are secret or personal and therefore written as <see cref="Mask"/>. A name matches
/// when, ignoring case and the characters <c>- _ . :</c>, it is one of the listed names or ends with a secret word
/// (so <c>X-Api-Key</c>, <c>partnerApiKey</c> and <c>refresh_token</c> all match). Members marked
/// <see cref="SensitiveDataAttribute"/> are masked whatever their name. The list is the "Never logged" table of
/// OBSERVABILITY.md.
/// </summary>
public static class SensitiveNames
{
    /// <summary>What a sensitive value is written as.</summary>
    public const string Mask = "***";

    private static readonly FrozenSet<string> Exact = FrozenSet.ToFrozenSet(
    [
        "authorization", "password", "token", "accesstoken", "apikey", "xapikey", "signingkey", "connectionstring",
        "recipientname", "recipientaddress", "recipientphone", "recipientemail", "email", "phone", "secret",
    ]);

    private static readonly string[] SecretSuffixes =
        ["password", "token", "apikey", "signingkey", "connectionstring", "secret"];

    /// <summary>Whether a property with this name is never written in clear text.</summary>
    /// <param name="name">The property or field name.</param>
    public static bool IsSensitive(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return false;
        }

        var normalised = Normalise(name);
        return Exact.Contains(normalised)
            || SecretSuffixes.Any(suffix => normalised.EndsWith(suffix, StringComparison.Ordinal));
    }

    /// <summary>Whether a property is masked by its name or by <see cref="SensitiveDataAttribute"/>.</summary>
    /// <param name="property">The property.</param>
    public static bool IsSensitive(PropertyInfo property)
    {
        ArgumentNullException.ThrowIfNull(property);
        return IsSensitive(property.Name) || property.IsDefined(typeof(SensitiveDataAttribute), inherit: true);
    }

    private static string Normalise(string name) =>
        string.Concat(name.Where(character => character is not ('-' or '_' or '.' or ':')))
            .ToLowerInvariant();
}
