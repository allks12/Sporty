using Sporty.E2ETests.Pages;
using Sporty.E2ETests.TestData;
using Sporty.E2ETests.Utils;

namespace Sporty.E2ETests.Tests;

//PageTest gives every test a fresh browser context and Page, so cookies (login) never leak between tests
public abstract class BaseTest : PageTest
{
    protected static string BaseUrl => GlobalSetup.BaseUrl;

    //Tests that prepare their own users or groups need the in-process app; against an external app they are skipped
    protected static TestDataSeeder Seeder =>
        GlobalSetup.Seeder ?? throw new IgnoreException("Needs the in-process Sporty app: leave BaseUrl in appsettings.json empty.");

    //Desktop width, so the top navbar is shown and the mobile bottom nav is hidden
    public override BrowserNewContextOptions ContextOptions() => new()
    {
        ViewportSize = new() { Width = 1400, Height = 900 }
    };

    [SetUp]
    public async Task OpenSporty()
    {
        Page.SetDefaultTimeout(ConfigReader.DefaultTimeoutSeconds * 1000);
        await Page.GotoAsync(BaseUrl);
    }

    protected async Task<HomePage> LoginAsDemoUserAsync()
    {
        var loginPage = await new HomePage(Page).Header.ClickLoginAsync();
        return await loginPage.LoginAsync(Credentials.DemoUserEmail, Credentials.DemoUserPassword);
    }

    protected Task<HomePage> LoginAsAdminAsync() => LoginAsAsync(Credentials.AdminEmail, Credentials.AdminPassword);

    protected Task<HomePage> LoginAsAsync(TestUser user) => LoginAsAsync(user.Email, user.Password);

    protected async Task<HomePage> LoginAsAsync(string email, string password)
    {
        var loginPage = await LoginPage.OpenAsync(Page, BaseUrl);
        return await loginPage.LoginAsync(email, password);
    }

    //A brand-new account, so the test does not see groups that other tests created
    protected async Task<TestUser> LoginAsNewUserAsync(string name = "Playwright Tester")
    {
        var user = await Seeder.CreateUserAsync(name);
        await LoginAsAsync(user);
        return user;
    }

    protected async Task<HomePage> OpenHomePageAsync()
    {
        await Page.GotoAsync(BaseUrl);
        return new HomePage(Page);
    }
}
