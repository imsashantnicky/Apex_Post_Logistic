namespace ApexPost.Branch.Services;

/// <summary>
/// The services that MauiProgram registers, for the pages. Shell creates a routed page without parameters, so the page
/// takes the services from here and hands them to the constructor of its view model.
/// </summary>
public static class AppServices
{
    private static IServiceProvider? _services;

    /// <summary>The one data service of the app.</summary>
    public static IShipmentDataService Data => Get<IShipmentDataService>();

    /// <summary>The shipments saved on this device.</summary>
    public static ShipmentCacheService SavedShipments => Get<ShipmentCacheService>();

    /// <summary>Asks the user a question.</summary>
    public static IDialogService Dialogs => Get<IDialogService>();

    /// <summary>Asks for the camera and the location.</summary>
    public static PermissionService Permissions => Get<PermissionService>();

    /// <summary>The intakes on this device.</summary>
    public static IntakeService Intakes => Get<IntakeService>();

    /// <summary>The branches.</summary>
    public static BranchService Branches => Get<BranchService>();

    /// <summary>The changes that the API doesn't have yet.</summary>
    public static OutboxService Outbox => Get<OutboxService>();

    /// <summary>Sends those changes.</summary>
    public static SyncService Sync => Get<SyncService>();

    /// <summary>Who is signed in.</summary>
    public static SessionContext Session => Get<SessionContext>();

    /// <summary>Keeps the container; called once at start-up.</summary>
    /// <param name="services">The container.</param>
    public static void Set(IServiceProvider services) => _services = services;

    private static T Get<T>()
        where T : notnull =>
        (_services ?? throw new InvalidOperationException("App has not set the services yet.")).GetRequiredService<T>();
}
