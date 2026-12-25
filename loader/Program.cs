using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.IO.Compression;
using Npgsql;

static class Program
{
    static async Task<int> Main(string[] args) =>
        await BuildApplication().Run(args);

    static LoaderApp BuildApplication() =>
        BuildServiceProvider()
        .GetRequiredService<LoaderApp>();

    static IServiceProvider BuildServiceProvider()
    {
        return HostExtensions.AddServices(Directory.GetCurrentDirectory())
            .AddSingleton<LoaderApp>()
            .BuildServiceProvider();   
    }
}