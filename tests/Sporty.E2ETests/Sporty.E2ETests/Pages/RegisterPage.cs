namespace Sporty.E2ETests.Pages;

public class RegisterPage : BasePage
{
    public const string Path = "/Identity/Account/Register";

    public RegisterPage(IPage page) : base(page) { }

    public static async Task<RegisterPage> OpenAsync(IPage page, string baseUrl)
    {
        await page.GotoAsync(baseUrl + Path);
        return new RegisterPage(page);
    }

    public ILocator NameInput => Page.Locator("#Input_Name");
    public ILocator EmailInput => Page.Locator("#Input_Email");
    public ILocator PasswordInput => Page.Locator("#Input_Password");
    public ILocator ConfirmPasswordInput => Page.Locator("#Input_ConfirmPassword");
    public ILocator ContactTypeSelect => Page.Locator("#Input_Contacts_0__ContactType");
    public ILocator ContactValueInput => Page.Locator("#Input_Contacts_0__ContactValue");
    public ILocator SubmitButton => Page.Locator("#registerSubmit");
    public ILocator SummaryErrors => Page.Locator("#registerForm [role='alert'] li");
    public ILocator LoginLink => Page.Locator("a.sporty-auth-link");

    public ILocator AllErrors => Page.Locator("#registerForm [role='alert'] li, #registerForm span.field-validation-error");

    //Field names as in the InputModel: Name, Email, Password, ConfirmPassword
    public ILocator FieldError(string field) => Page.Locator($"span[data-valmsg-for='Input.{field}']");

    public async Task<RegisterPage> FillFormAsync(string name, string email, string password, string? confirmPassword = null, bool withContact = true)
    {
        await NameInput.FillAsync(name);
        await EmailInput.FillAsync(email);
        //At least one contact is required, so every test fills one and checks only its own field
        if (withContact)
        {
            await ContactTypeSelect.SelectOptionAsync("Phone");
            await ContactValueInput.FillAsync("0888 000 000");
        }
        await PasswordInput.FillAsync(password);
        await ConfirmPasswordInput.FillAsync(confirmPassword ?? password);
        return this;
    }

    public async Task<HomePage> RegisterAsync(string name, string email, string password)
    {
        await FillFormAsync(name, email, password);
        await SubmitButton.ClickAsync();
        await Page.WaitForURLAsync(url => !url.Contains(Path));
        return new HomePage(Page);
    }

    //Client-side errors stop the form in the browser, server errors come back on a new page
    public async Task<RegisterPage> RegisterExpectingErrorsAsync(string name, string email, string password, string? confirmPassword = null, bool withContact = true)
    {
        await FillFormAsync(name, email, password, confirmPassword, withContact);
        await SubmitButton.ClickAsync();
        return this;
    }

    public async Task<RegisterPage> SubmitEmptyFormAsync()
    {
        await SubmitButton.ClickAsync();
        return this;
    }

    public async Task<LoginPage> ClickLoginLinkAsync()
    {
        await LoginLink.ClickAsync();
        return new LoginPage(Page);
    }
}
