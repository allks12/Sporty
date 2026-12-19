using Sporty.E2ETests.Pages;
using Sporty.E2ETests.Utils;

namespace Sporty.E2ETests.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class HomePageTests : BaseTest
{
    [Test]
    public async Task HomePage_Opened_ShowsHeroSection()
    {
        var homePage = new HomePage(Page);

        await Expect(Page).ToHaveTitleAsync("Начало - Sporty.Web");
        await Expect(homePage.HeroHeading).ToHaveTextAsync("Излез. Играй. Повтори.");
        await Expect(homePage.FindNextGameButton).ToHaveTextAsync("Намери следващата игра →");
        await Expect(homePage.CreateGroupButton).ToHaveTextAsync("Създай група");
    }

    [Test]
    public async Task FindNextGame_Clicked_OpensSearchPage()
    {
        var homePage = new HomePage(Page);

        var searchPage = await homePage.ClickFindNextGameAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/Groups$"));
        await Expect(searchPage.Heading).ToHaveTextAsync("Търсене на игри");
    }

    [Test]
    public async Task CreateGroup_AsGuest_RedirectsToLogin()
    {
        var homePage = new HomePage(Page);

        var loginPage = await homePage.ClickCreateGroupAsGuestAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/Identity/Account/Login\\?ReturnUrl=%2FGroups%2FCreate"));
        await Expect(loginPage.Heading).ToHaveTextAsync("Вход");
    }

    [Test]
    public async Task CreateGroup_AsLoggedInUser_OpensCreateGroupPage()
    {
        var homePage = await LoginAsDemoUserAsync();

        var createGroupPage = await homePage.ClickCreateGroupAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/Groups/Create$"));
        await Expect(createGroupPage.Heading).ToHaveTextAsync("Създай група");
    }

    [Test]
    public async Task Header_AsGuest_ShowsLoginAndRegister()
    {
        var header = new HomePage(Page).Header;

        await Expect(header.LoginLink).ToBeVisibleAsync();
        await Expect(header.RegisterLink).ToBeVisibleAsync();
        await Expect(header.MyGroupsLink).Not.ToBeVisibleAsync();
        await Expect(header.LogoutButton).Not.ToBeVisibleAsync();
    }

    [Test]
    public async Task Header_AsLoggedInUser_ShowsMyGroupsAndLogout()
    {
        var homePage = await LoginAsDemoUserAsync();

        await Expect(homePage.HeroHeading).ToBeVisibleAsync();
        await Expect(homePage.Header.MyGroupsLink).ToBeVisibleAsync();
        await Expect(homePage.Header.LogoutButton).ToBeVisibleAsync();
        await Expect(homePage.Header.LoginLink).Not.ToBeVisibleAsync();
    }

    [Test]
    public async Task Logout_FromHomePage_ShowsGuestHeaderAgain()
    {
        var homePage = await LoginAsDemoUserAsync();

        homePage = await homePage.Header.LogoutAsync();

        await Expect(homePage.HeroHeading).ToBeVisibleAsync();
        await Expect(homePage.Header.LoginLink).ToBeVisibleAsync();
        await Expect(homePage.Header.LogoutButton).Not.ToBeVisibleAsync();
    }

    [Test]
    public async Task BrandLogo_FromSearchPage_ReturnsToHomePage()
    {
        var searchPage = await new HomePage(Page).Header.ClickSearchAsync();
        await Expect(searchPage.Heading).ToHaveTextAsync("Търсене на игри");

        var homePage = await searchPage.Header.ClickBrandAsync();

        await Expect(Page).ToHaveURLAsync(BaseUrl + "/");
        await Expect(homePage.HeroHeading).ToBeVisibleAsync();
    }
}
