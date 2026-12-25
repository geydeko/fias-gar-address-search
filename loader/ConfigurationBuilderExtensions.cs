using Microsoft.Extensions.Configuration;

public static class ConfigurationBuilderExtensions
{
    public static IConfigurationBuilder AddAppConfiguration(this IConfigurationBuilder configurationBuilder, string basePath)
    {
        return configurationBuilder.AddJsonFile(Path.Combine(basePath ?? string.Empty, "appsettings.json"),
            optional: false, reloadOnChange: true);
    }
}