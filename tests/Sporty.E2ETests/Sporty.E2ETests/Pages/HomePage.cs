namespace Sporty.E2ETests.Pages;

public class HomePage : BasePage
{
    public HomePage(IPage page) : base(page) { }

    public ILocator HeroHeading => Page.Locator(".sporty-hero h1");
    public ILocator FindNextGameButton => Page.Locator(".sporty-hero-actions .sporty-button-primary");
    public ILocator CreateGroupButton => Page.Locator(".sporty-hero-actions .sporty-button-secondary");
    public ILocator UpcomingHeading => Page.Locator(".sporty-upcoming h2");
    public ILocator GameCards => Page.Locator(".sporty-games-grid .sporty-game-card");
    public ILocator AllGroupsButton => Page.Locator(".sporty-all-groups");

    public ILocator GameCard(string title) => GameCards.Filter(new() { Has = Page.Locator("h3", new() { HasTextString = title }) });
    public ILocator GameCardCategory(string title) => GameCard(title).Locator(".sporty-game-category");
    public ILocator GameCardStatus(string title) => GameCard(title).Locator(".sporty-game-status");
    public ILocator GameCardParticipants(string title) => GameCard(title).Locator(".sporty-game-card-footer span");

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
