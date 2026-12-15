namespace Sporty.E2ETests.Pages.Components;

public class SearchResultCard
{
    public SearchResultCard(ILocator root)
    {
        Root = root;
    }

    public ILocator Root { get; }
    public ILocator Sport => Root.Locator(".sporty-game-category");
    public ILocator Status => Root.Locator(".sporty-game-status");
    public ILocator Title => Root.Locator("h3");
    public ILocator StartsAt => Root.Locator("p").First;
    public ILocator Location => Root.Locator(".sporty-game-location");
    public ILocator Limits => Root.Locator(".sporty-game-limits");
    public ILocator Participants => Root.Locator(".sporty-game-card-footer span").Nth(0);
    public ILocator FreePlaces => Root.Locator(".sporty-game-card-footer span").Nth(1);
}
