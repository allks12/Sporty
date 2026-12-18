namespace Sporty.E2ETests.Pages.Admin;

//The admin area has its own layout: a sidebar and a top bar instead of the site navbar
public abstract class AdminPage : BasePage
{
    protected AdminPage(IPage page) : base(page) { }

    public ILocator LogoutButton => Page.Locator("header.admin-topbar form button[type='submit']");

    public async Task<HomePage> LogoutAsync()
    {
        await SubmitPostAsync(LogoutButton);
        await Header.LoginLink.WaitForAsync();
        return new HomePage(Page);
    }
}
