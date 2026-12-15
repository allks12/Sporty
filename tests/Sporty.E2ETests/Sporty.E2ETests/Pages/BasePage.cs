using Sporty.E2ETests.Pages.Components;

namespace Sporty.E2ETests.Pages;

public abstract class BasePage
{
    protected readonly IPage Page;

    public HeaderComponent Header { get; }

    public MobileNavComponent MobileNav { get; }

    protected BasePage(IPage page)
    {
        Page = page;
        Header = new HeaderComponent(page);
        MobileNav = new MobileNavComponent(page);
    }

    public ILocator Heading => Page.Locator("main h1");

    public Task<bool> HasNoHorizontalScrollAsync() =>
        Page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= document.documentElement.clientWidth");

    //For a GET form or a link that changes the query string: returns once the new page is there
    protected async Task ClickAndWaitForNewUrlAsync(ILocator target)
    {
        var before = Page.Url;
        await target.ClickAsync();
        await Page.WaitForURLAsync(url => url != before);
    }

    //For a POST form: returns once the server has answered, so the change is already saved
    protected async Task SubmitPostAsync(ILocator submitButton)
    {
        await Page.RunAndWaitForResponseAsync(
            () => submitButton.ClickAsync(),
            response => response.Request.Method == "POST" && response.Request.IsNavigationRequest);
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
    }

    //For a POST form with onsubmit="return confirm(...)": Playwright dismisses dialogs by default,
    //which would cancel the submit, so the confirm is accepted first
    protected async Task SubmitPostAcceptingConfirmAsync(ILocator submitButton)
    {
        void Accept(object? sender, IDialog dialog) => _ = dialog.AcceptAsync();

        Page.Dialog += Accept;
        try
        {
            await SubmitPostAsync(submitButton);
        }
        finally
        {
            Page.Dialog -= Accept;
        }
    }
}
