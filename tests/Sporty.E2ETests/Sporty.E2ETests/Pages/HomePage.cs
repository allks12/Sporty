namespace Sporty.E2ETests.Pages;

public class HomePage : BasePage
{
    public HomePage(IPage page) : base(page) { }

    public ILocator HeroHeading => Page.Locator(".sporty-hero h1");
    public ILocator FindNextGameButton => Page.Locator(".sporty-hero-actions .sporty-button-primary");
    public ILocator CreateGroupButton => Page.Locator(".sporty-hero-actions .sporty-button-secondary");

    public async Task<GroupsSearchPage> ClickFindNextGameAsync()
    {
        await FindNextGameButton.ClickAsync();
        return new GroupsSearchPage(Page);
    }

    //Only for a logged-in user. A guest is redirected to the login page, see ClickCreateGroupAsGuestAsync.
    public async Task<CreateGroupPage> ClickCreateGroupAsync()
    {
        await CreateGroupButton.ClickAsync();
        return new CreateGroupPage(Page);
    }

    public async Task<LoginPage> ClickCreateGroupAsGuestAsync()
    {
        await CreateGroupButton.ClickAsync();
        return new LoginPage(Page);
    }
}
