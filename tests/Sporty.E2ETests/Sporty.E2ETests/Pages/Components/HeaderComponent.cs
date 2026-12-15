using Sporty.E2ETests.Pages.Admin;

namespace Sporty.E2ETests.Pages.Components;

public class HeaderComponent
{
    private readonly IPage page;

    public HeaderComponent(IPage page)
    {
        this.page = page;
    }

    public ILocator BrandLink => page.Locator(".sporty-header .navbar-brand");
    public ILocator SearchLink => page.Locator("#sporty-menu a[href='/Groups']");
    public ILocator MyGroupsLink => page.Locator("#sporty-menu a[href='/Groups/Mine']");
    public ILocator AdminLink => page.Locator("#sporty-menu a[href='/Admin']");
    public ILocator LoginLink => page.Locator("#login");
    public ILocator RegisterLink => page.Locator("#register");
    public ILocator LogoutButton => page.Locator("#logout");

    public async Task<HomePage> ClickBrandAsync()
    {
        await BrandLink.ClickAsync();
        return new HomePage(page);
    }

    public async Task<GroupsSearchPage> ClickSearchAsync()
    {
        await SearchLink.ClickAsync();
        return new GroupsSearchPage(page);
    }

    public async Task<MyGroupsPage> ClickMyGroupsAsync()
    {
        await MyGroupsLink.ClickAsync();
        return new MyGroupsPage(page);
    }

    public async Task<AdminDashboardPage> ClickAdminAsync()
    {
        await AdminLink.ClickAsync();
        return new AdminDashboardPage(page);
    }

    public async Task<LoginPage> ClickLoginAsync()
    {
        await LoginLink.ClickAsync();
        return new LoginPage(page);
    }

    public async Task<RegisterPage> ClickRegisterAsync()
    {
        await RegisterLink.ClickAsync();
        return new RegisterPage(page);
    }

    public async Task<HomePage> LogoutAsync()
    {
        await LogoutButton.ClickAsync();
        await LoginLink.WaitForAsync();
        return new HomePage(page);
    }
}
