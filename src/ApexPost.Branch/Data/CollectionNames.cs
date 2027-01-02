namespace ApexPost.Branch.Data;

/// <summary>The collections of the database.</summary>
public static class CollectionNames
{
    /// <summary>Shipments that the API sent.</summary>
    public const string Shipments = "shipments";

    /// <summary>The intakes made on this device.</summary>
    public const string Intakes = "intakes";

    /// <summary>Changes that wait to be sent to the API.</summary>
    public const string Outbox = "outbox";

    /// <summary>Received push messages.</summary>
    public const string Notifications = "notifications";

    /// <summary>Everything that exists once, such as the list of branches.</summary>
    public const string Meta = "meta";

    /// <summary>All of them.</summary>
    public static readonly IReadOnlyList<string> All = [Shipments, Intakes, Outbox, Notifications, Meta];
}
