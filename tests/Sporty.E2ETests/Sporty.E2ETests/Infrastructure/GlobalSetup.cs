using Sporty.E2ETests.Infrastructure;
using Sporty.E2ETests.TestData;
using Sporty.E2ETests.Utils;

namespace Sporty.E2ETests;

//Must stay in the root namespace, so NUnit runs it once around all tests: one Sporty app for every test
[SetUpFixture]
public class GlobalSetup
{
    private static SportyServer? server;

    public static string BaseUrl { get; private set; } = "";

    //Writes users and groups straight to the database. Null when the tests run against an app
    //started with `dotnet run` (BaseUrl in appsettings.json), because then its database is out of reach.
    public static TestDataSeeder? Seeder { get; private set; }

    [OneTimeSetUp]
    public void StartSporty()
    {
        if (ConfigReader.BaseUrl is { } configuredUrl)
        {
            BaseUrl = configuredUrl;
            return;
        }

        server = new SportyServer();
        BaseUrl = server.BaseUrl;
        Seeder = new TestDataSeeder(server.Services);
    }

    [OneTimeTearDown]
    public async Task StopSporty()
    {
        if (server is not null)
        {
            await server.DisposeAsync();
        }
    }
}
