namespace ApexPost.Branch;

/// <summary>The names of the parameters that pages pass to each other, and how a view model reads them.</summary>
public static class QueryKeys
{
    /// <summary>In a URI: the shipment to show, change or create.</summary>
    public const string TrackingNumber = "trackingNumber";

    /// <summary>In a URI: <see cref="CreateMode"/> opens the form for a new shipment.</summary>
    public const string Mode = "mode";

    /// <summary>The value of <see cref="Mode"/> for a new shipment.</summary>
    public const string CreateMode = "create";

    /// <summary>In a URI: what the scanner is opened for.</summary>
    public const string Purpose = "purpose";

    /// <summary>As an object, from the scanner to the page below it: the number.</summary>
    public const string ScannedValue = "ScannedValue";

    /// <summary>As an object, from the scanner to the page below it: the purpose it was opened with.</summary>
    public const string ScannedFor = "Purpose";

    /// <summary>As an object, from the dispatch bag to the scanner (the open bag) and to its summary (the closed one).</summary>
    public const string Bag = "Bag";

    /// <summary>Reads a text from a URI. Shell gives it to IQueryAttributable as it stands in the URI, still escaped.</summary>
    /// <param name="query">What the view model received.</param>
    /// <param name="key">One of the names above.</param>
    /// <returns>The text, or an empty text when it was not passed.</returns>
    public static string ReadText(this IDictionary<string, object> query, string key)
    {
        ArgumentNullException.ThrowIfNull(query);
        return query.TryGetValue(key, out var value) && value is string text
            ? Uri.UnescapeDataString(text)
            : string.Empty;
    }
}
