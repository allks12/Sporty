namespace Sporty.E2ETests.Pages;

public class MyGroupsPage : BasePage
{
    public const string Path = "/Groups/Mine";

    public MyGroupsPage(IPage page) : base(page) { }

    public static async Task<MyGroupsPage> OpenAsync(IPage page, string baseUrl)
    {
        await page.GotoAsync(baseUrl + Path);
        return new MyGroupsPage(page);
    }

    public ILocator GroupCards => Page.Locator("main .sporty-details-card");
    public ILocator GroupLocations => GroupCards.Locator("p:not(.sporty-details-muted)");
    public ILocator CreateGroupLink => Page.Locator("main a.sporty-button-primary");

    //The location line of a card is "<address>, <district>"
    public ILocator GroupCard(string address) =>
        GroupCards.Filter(new() { Has = Page.Locator("p", new() { HasTextString = address + "," }) });

    public ILocator GroupHeading(string address) => GroupCard(address).Locator("h2");
    public ILocator GroupLocation(string address) => GroupCard(address).Locator("p").First;
    public ILocator GroupParticipants(string address) => GroupCard(address).Locator("p.sporty-details-muted");

    public async Task<MyGroupsPage> DeleteGroupAsync(string address)
    {
        await SubmitPostAsync(GroupCard(address).Locator("form button[type='submit']"));
        return this;
    }

    public async Task<CreateGroupPage> ClickCreateGroupAsync()
    {
        await CreateGroupLink.ClickAsync();
        return new CreateGroupPage(Page);
    }
}
