namespace ApexPost.Courier.Offline.Scans;

/// <summary>
/// Protects the free-text fields of a stored scan (<c>notes</c>, <c>location</c>) at rest. Fields used in a query
/// filter (tracking number, courier id, status, type) stay readable, so the indexed SQL++ queries keep working.
/// See MOBILE-SECURITY.md, "Offline store".
/// </summary>
public interface IScanFieldCipher
{
    /// <summary>The value as it is written to the database.</summary>
    /// <param name="value">The plain value.</param>
    string Protect(string value);

    /// <summary>The plain value of a stored field; a value stored before encryption is returned as it is.</summary>
    /// <param name="value">The stored value.</param>
    /// <exception cref="FormatException">The value is encrypted but cannot be decrypted with this key.</exception>
    string Unprotect(string value);
}
