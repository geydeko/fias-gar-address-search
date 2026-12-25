using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using gar.DataAccess;

public static class HostExtensions
{
    public static ServiceCollection AddServices(string basePath)
    {
        var services = new ServiceCollection();
        var configurationRoot = BuildConfigurationHierarchy(basePath);

        services.AddTransient<IFIleLoaderService, FileLoaderService>();
        services.AddTransient<IDataTransferService, DataTransferService>();
        services.AddSingleton<IDbConnectionFactory, NpgsqlConnectionFactory>();
        services.AddLogging(cfg =>
        {
            cfg.AddConsole();
        });

        services.Configure<DatabaseOptions>(cfg => cfg.ConnectionString = configurationRoot.GetConnectionString("gar")!);

        return services;
    }

    private static IConfigurationRoot BuildConfigurationHierarchy(string basePath)
        => new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddAppConfiguration(basePath)
            .Build();
}