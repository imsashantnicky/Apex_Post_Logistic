namespace ApexPost.Branch.Services;

/// <summary>
/// The services of the app, set once by <see cref="App"/>. Shell creates a routed page without parameters, so the page
/// takes the services from here and hands them to the constructor of its view model.
/// </summary>
public static class AppServices
{
    private static IShipmentDataService? _data;
    private static IDialogService? _dialogs;
    private static PermissionService? _permissions;
    private static SessionContext? _session;

    /// <summary>The one data service of the app.</summary>
    public static IShipmentDataService Data => _data ?? throw NotSet();

    /// <summary>Asks the user a question.</summary>
    public static IDialogService Dialogs => _dialogs ?? throw NotSet();

    /// <summary>Asks for the camera and the location.</summary>
    public static PermissionService Permissions => _permissions ?? throw NotSet();

    /// <summary>The intakes on this device.</summary>
    public static IntakeStore Intakes { get; } = new();

    /// <summary>Who is signed in.</summary>
    public static SessionContext Session => _session ?? throw NotSet();

    /// <summary>Keeps the services; called once at start-up.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="dialogs">The dialogs.</param>
    /// <param name="session">The session.</param>
    public static void Set(IShipmentDataService data, IDialogService dialogs, SessionContext session) =>
        (_data, _dialogs, _permissions, _session) = (data, dialogs, new PermissionService(dialogs), session);

    private static InvalidOperationException NotSet() => new("App has not set the services yet.");
}
