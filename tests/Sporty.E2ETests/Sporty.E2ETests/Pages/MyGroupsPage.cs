using System.Text.RegularExpressions;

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

    //Cards of the groups the user organizes ("Организирам" section)
    public ILocator GroupCards => Page.Locator("#organized-groups .sporty-game-card");
    public ILocator GroupLocations => GroupCards.Locator(".sporty-game-location");
    public ILocator CreateGroupLink => Page.Locator("main a.sporty-my-groups-create");

    //The location line of a card holds only the address; the district is in the heading
    public ILocator GroupCard(string address) =>
        GroupCards.Filter(new()
        {
            Has = Page.Locator(".sporty-game-location", new() { HasTextRegex = new Regex($"^\\s*{Regex.Escape(address)}\\s*$") })
        });

    //"<sport> — <district>"
    public ILocator GroupHeading(string address) => GroupCard(address).Locator("h3");
    //"dd.MM.yyyy • HH:mm"
    public ILocator GroupDateTime(string address) => GroupCard(address).Locator("p:not([class])");
    public ILocator GroupLocation(string address) => GroupCard(address).Locator(".sporty-game-location");
    //"<registered> от <max> участници"
    public ILocator GroupParticipants(string address) => GroupCard(address).Locator(".sporty-game-card-footer > span");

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
