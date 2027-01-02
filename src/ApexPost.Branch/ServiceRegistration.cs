using ApexPost.Branch.Data;
using ApexPost.Branch.Services;

namespace ApexPost.Branch;

/// <summary>Registers the services. All are singletons, because the app has one user and one database.</summary>
internal static class ServiceRegistration
{
    private const string DatabaseFolder = "couchbase";

    /// <summary>The database, the repositories on it and the services above them.</summary>
    /// <param name="services">The container of the app.</param>
    public static IServiceCollection AddBranchServices(this IServiceCollection services)
    {
        services.AddSingleton(_ => new CouchbaseDatabase(Path.Combine(FileSystem.AppDataDirectory, DatabaseFolder)));
        services.AddSingleton<IShipmentRepository, ShipmentRepository>();
        services.AddSingleton<IIntakeRepository, IntakeRepository>();
        services.AddSingleton<IOutboxRepository, OutboxRepository>();
        services.AddSingleton<IMetaRepository, MetaRepository>();

        services.AddSingleton<ShipmentCacheService>();
        services.AddSingleton<BranchService>();
        services.AddSingleton<OutboxService>();
        services.AddSingleton<SyncService>();
        services.AddSingleton<IOutboxApi>(provider => provider.GetRequiredService<ApiShipmentDataService>());
        services.AddSingleton(Connectivity.Current);
        services.AddSingleton(provider =>
            new IntakeService(
                provider.GetRequiredService<IIntakeRepository>(),
                provider.GetRequiredService<OutboxService>(),
                IntakeService.Folder));

        services.AddSingleton(SecureStorage.Default);
        services.AddSingleton(Preferences.Default);
        services.AddSingleton<TokenStorageService>();
        services.AddSingleton<DeviceIdService>();
        services.AddSingleton<SessionContext>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<PermissionService>();
        services.AddSingleton<ApiShipmentDataService>();
        services.AddSingleton<IShipmentDataService>(provider => new CachingShipmentDataService(
            provider.GetRequiredService<ApiShipmentDataService>(),
            provider.GetRequiredService<ShipmentCacheService>()));
        return services;
    }
}
