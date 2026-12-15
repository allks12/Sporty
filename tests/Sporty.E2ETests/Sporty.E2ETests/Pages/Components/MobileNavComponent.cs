namespace Sporty.E2ETests.Pages.Components;

public class MobileNavComponent
{
    private readonly IPage page;

    public MobileNavComponent(IPage page)
    {
        this.page = page;
    }

    public ILocator Root => page.Locator("nav.sporty-mobile-nav");
    public ILocator ItemLabels => Root.Locator(".sporty-mobile-nav-item span");
    public ILocator SearchItem => Root.Locator("a[href='/Groups']");

    public async Task<GroupsSearchPage> ClickSearchAsync()
    {
        await SearchItem.ClickAsync();
        return new GroupsSearchPage(page);
    }
}
