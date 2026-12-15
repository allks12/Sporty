using Microsoft.Extensions.Configuration;

namespace Sporty.E2ETests.Utils;

public static class ConfigReader
{
    private static readonly IConfigurationRoot Config = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: false)
        .Build();

    //Empty: the tests start Sporty themselves.
    //Set it (e.g. "http://localhost:5019") to run against an app you started with `dotnet run`.
    public static string? BaseUrl => string.IsNullOrWhiteSpace(Config["BaseUrl"]) ? null : Config["BaseUrl"]!.TrimEnd('/');

    public static int DefaultTimeoutSeconds => int.Parse(Config["DefaultTimeoutSeconds"] ?? "10");
}
