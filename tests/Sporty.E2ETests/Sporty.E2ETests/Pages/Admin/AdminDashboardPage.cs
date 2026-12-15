namespace Sporty.E2ETests.Pages.Admin;

public class AdminDashboardPage : AdminPage
{
    public const string Path = "/Admin";

    public AdminDashboardPage(IPage page) : base(page) { }

    public static async Task<AdminDashboardPage> OpenAsync(IPage page, string baseUrl)
    {
        await page.GotoAsync(baseUrl + Path);
        return new AdminDashboardPage(page);
    }

    public ILocator MenuItems => Page.Locator("main a.admin-card .fw-bold");
    public ILocator UsersLink => Page.Locator("main a.admin-card[href='/Admin/Users']");
    public ILocator GroupsLink => Page.Locator("main a.admin-card[href='/Admin/Groups']");

    public async Task<AdminUsersPage> OpenUsersAsync()
    {
        await UsersLink.ClickAsync();
        return new AdminUsersPage(Page);
    }

    public async Task<AdminGroupsPage> OpenGroupsAsync()
    {
        await GroupsLink.ClickAsync();
        return new AdminGroupsPage(Page);
    }
}
