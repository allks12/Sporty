namespace Sporty.E2ETests.Pages;

public class LoginPage : BasePage
{
    public const string Path = "/Identity/Account/Login";

    public LoginPage(IPage page) : base(page) { }

    public static async Task<LoginPage> OpenAsync(IPage page, string baseUrl)
    {
        await page.GotoAsync(baseUrl + Path);
        return new LoginPage(page);
    }

    public ILocator EmailInput => Page.Locator("#Input_Email");
    public ILocator PasswordInput => Page.Locator("#Input_Password");
    public ILocator LoginButton => Page.Locator("#login-submit");
    public ILocator SummaryErrors => Page.Locator("#account [role='alert'] li");
    public ILocator EmailError => Page.Locator("span[data-valmsg-for='Input.Email']");
    public ILocator PasswordError => Page.Locator("span[data-valmsg-for='Input.Password']");
    public ILocator RegisterLink => Page.Locator("a.sporty-auth-link");

    public async Task<HomePage> LoginAsync(string email, string password)
    {
        await SubmitCredentialsAsync(email, password);
        return new HomePage(Page);
    }

    public async Task<LoginPage> LoginExpectingErrorAsync(string email, string password)
    {
        await EmailInput.FillAsync(email);
        await PasswordInput.FillAsync(password);
        await SubmitPostAsync(LoginButton);
        return this;
    }

    //Clicking "Вход" with empty fields is stopped by the client-side validation, nothing is sent
    public async Task<LoginPage> SubmitEmptyFormAsync()
    {
        await LoginButton.ClickAsync();
        return this;
    }

    public async Task<RegisterPage> ClickRegisterLinkAsync()
    {
        await RegisterLink.ClickAsync();
        return new RegisterPage(Page);
    }

    private async Task SubmitCredentialsAsync(string email, string password)
    {
        await EmailInput.FillAsync(email);
        await PasswordInput.FillAsync(password);
        await LoginButton.ClickAsync();
        await Page.WaitForURLAsync(url => !url.Contains(Path));
    }
}
