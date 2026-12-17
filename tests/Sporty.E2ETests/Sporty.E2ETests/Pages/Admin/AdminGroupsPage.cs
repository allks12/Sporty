namespace Sporty.E2ETests.Pages.Admin;

public class AdminGroupsPage : AdminPage
{
    public const string Path = "/Admin/Groups";

    public AdminGroupsPage(IPage page) : base(page) { }

    public static async Task<AdminGroupsPage> OpenAsync(IPage page, string baseUrl)
    {
        await page.GotoAsync(baseUrl + Path);
        return new AdminGroupsPage(page);
    }

    public ILocator Rows => Page.Locator("main table tbody tr");

    //Columns: group (sport + participant count), start, place, organizer, status, actions (cancel, delete)
    public ILocator GroupRow(string location) =>
        Rows.Filter(new() { Has = Page.Locator("td:nth-child(3)", new() { HasTextString = location }) });

    public ILocator GroupSport(string location) => GroupRow(location).Locator("td").Nth(0).Locator(".fw-semibold");
    public ILocator GroupStart(string location) => GroupRow(location).Locator("td").Nth(1);
    public ILocator GroupOrganizer(string location) => GroupRow(location).Locator("td").Nth(3);
    public ILocator DeleteButton(string location) => GroupRow(location).GetByRole(AriaRole.Button, new() { Name = "Изтрий", Exact = true });

    public ILocator DeleteReasonInput(string location) => GroupRow(location).GetByPlaceholder("Причина за изтриване");

    public async Task<AdminGroupsPage> DeleteGroupAsync(string location, string reason = "Тестово изтриване")
    {
        await DeleteReasonInput(location).FillAsync(reason);
        await SubmitPostAcceptingConfirmAsync(DeleteButton(location));
        return this;
    }
}
