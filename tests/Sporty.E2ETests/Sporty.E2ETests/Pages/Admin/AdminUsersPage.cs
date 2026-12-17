namespace Sporty.E2ETests.Pages.Admin;

public class AdminUsersPage : AdminPage
{
    public const string Path = "/Admin/Users";

    public AdminUsersPage(IPage page) : base(page) { }

    public static async Task<AdminUsersPage> OpenAsync(IPage page, string baseUrl)
    {
        await page.GotoAsync(baseUrl + Path);
        return new AdminUsersPage(page);
    }

    public ILocator Rows => Page.Locator("main table tbody tr");

    //Columns: name, e-mail, access (active/blocked), actions (block/unblock, delete)
    public ILocator UserRow(string email) =>
        Rows.Filter(new() { Has = Page.Locator("td:nth-child(2)", new() { HasTextRegex = new Regex($"^{Regex.Escape(email)}$") }) });

    public ILocator UserName(string email) => UserRow(email).Locator("td").Nth(0);
    public ILocator DeleteButton(string email) => UserRow(email).GetByRole(AriaRole.Button, new() { Name = "Изтрий", Exact = true });

    public async Task<AdminUsersPage> DeleteUserAsync(string email)
    {
        await SubmitPostAcceptingConfirmAsync(DeleteButton(email));
        return this;
    }
}
