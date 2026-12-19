using Sporty.E2ETests.Pages;

namespace Sporty.E2ETests.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class ResponsiveLayoutTests : BaseTest
{
    public override BrowserNewContextOptions ContextOptions() => new()
    {
        ViewportSize = new() { Width = 360, Height = 780 },
        DeviceScaleFactor = 2,
        IsMobile = true,
        HasTouch = true
    };

    [TestCase("/")]
    [TestCase("/Groups")]
    [TestCase(LoginPage.Path)]
    [TestCase(RegisterPage.Path)]
    public async Task PublicPage_At360px_HasNoHorizontalScroll(string path)
    {
        await Page.GotoAsync(BaseUrl + path);

        Assert.That(await new HomePage(Page).HasNoHorizontalScrollAsync(), Is.True, $"{path} is wider than 360px.");
    }

    
    [Test]
    public async Task HomePage_WithLongAddressWithoutSpaces_At360px_HasNoHorizontalScroll()
    {
        var organizer = await Seeder.CreateUserAsync();
        await Seeder.CreateGroupAsync(organizer.Id, DateTime.Today.AddDays(1).AddHours(10),
            location: "ЮженПаркСофияИгрищеНомерЕдноДоФонтанаСРозите");

        await Page.GotoAsync(BaseUrl);

        Assert.That(await new HomePage(Page).HasNoHorizontalScrollAsync(), Is.True, "A long address makes the home page wider than 360px.");
        await new HomePage(Page).MobileNav.ClickSearchAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Groups$"));
    }

    [TestCase(CreateGroupPage.Path)]
    [TestCase(MyGroupsPage.Path)]
    public async Task UserPage_At360px_HasNoHorizontalScroll(string path)
    {
        await LoginAsNewUserAsync();

        await Page.GotoAsync(BaseUrl + path);

        Assert.That(await new HomePage(Page).HasNoHorizontalScrollAsync(), Is.True, $"{path} is wider than 360px.");
    }

    [Test]
    public async Task MobileNav_At360px_IsShownWithAllItems()
    {
        var homePage = await OpenHomePageAsync();

        await Expect(homePage.MobileNav.Root).ToBeVisibleAsync();
        await Expect(homePage.MobileNav.ItemLabels).ToHaveTextAsync(["Начало", "Търсене", "Моите групи", "Известия"]);
    }

    [Test]
    public async Task MobileNav_SearchItem_OpensSearchPage()
    {
        var searchPage = await (await OpenHomePageAsync()).MobileNav.ClickSearchAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/Groups$"));
        await Expect(searchPage.Heading).ToHaveTextAsync("Търсене на игри");
    }

    [Test]
    public async Task MobileNav_OnLoginPage_IsHidden()
    {
        var loginPage = await LoginPage.OpenAsync(Page, BaseUrl);

        await Expect(loginPage.Heading).ToHaveTextAsync("Вход");
        await Expect(loginPage.MobileNav.Root).ToHaveCountAsync(0);
    }

    [Test]
    public async Task MobileNav_OnDesktop_IsHidden()
    {
        //This one check needs a desktop window, so it opens its own context next to the phone one
        await using var desktop = await Browser.NewContextAsync(new() { ViewportSize = new() { Width = 1400, Height = 900 } });
        var page = await desktop.NewPageAsync();
        await page.GotoAsync(BaseUrl);
        var homePage = new HomePage(page);

        await Expect(homePage.MobileNav.Root).Not.ToBeVisibleAsync();
        await Expect(homePage.Header.LoginLink).ToBeVisibleAsync();
    }
}
