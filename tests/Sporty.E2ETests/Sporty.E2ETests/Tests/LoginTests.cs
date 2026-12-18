using Sporty.E2ETests.Pages;
using Sporty.E2ETests.Utils;

namespace Sporty.E2ETests.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class LoginTests : BaseTest
{
    [Test]
    public async Task LoginPage_Opened_ShowsTheForm()
    {
        var loginPage = await LoginPage.OpenAsync(Page, BaseUrl);

        await Expect(Page).ToHaveTitleAsync("Вход - Sporty.Web");
        await Expect(loginPage.EmailInput).ToBeVisibleAsync();
        await Expect(loginPage.PasswordInput).ToBeVisibleAsync();
    }

    //A wrong password and an unknown e-mail must look the same, so the form does not reveal who has an account
    [TestCase(Credentials.DemoUserEmail, "WrongPassword1!", TestName = "Login_WithWrongPassword_ShowsErrorAndStaysLoggedOut")]
    [TestCase("nobody@sporty.test", "Whatever1!", TestName = "Login_WithUnknownEmail_ShowsErrorAndStaysLoggedOut")]
    public async Task Login_WithWrongCredentials_ShowsErrorAndStaysLoggedOut(string email, string password)
    {
        var loginPage = await (await LoginPage.OpenAsync(Page, BaseUrl))
            .LoginExpectingErrorAsync(email, password);

        await Expect(loginPage.SummaryErrors).ToHaveTextAsync("Invalid login attempt.");
        await Expect(loginPage.Heading).ToHaveTextAsync("Вход");
        await Expect(loginPage.Header.LoginLink).ToBeVisibleAsync();
    }

    [Test]
    public async Task Login_WithEmptyFields_ShowsRequiredErrors()
    {
        var loginPage = await (await LoginPage.OpenAsync(Page, BaseUrl)).SubmitEmptyFormAsync();

        await Expect(loginPage.EmailError).Not.ToBeEmptyAsync();
        await Expect(loginPage.PasswordError).Not.ToBeEmptyAsync();
    }

    [Test]
    public async Task Login_AsAdmin_ShowsAdminLink()
    {
        var homePage = await LoginAsAdminAsync();

        await Expect(homePage.Header.AdminLink).ToBeVisibleAsync();
        await Expect(homePage.Header.MyGroupsLink).ToBeVisibleAsync();
    }

    [Test]
    public async Task Login_AsRegularUser_HidesAdminLink()
    {
        var homePage = await LoginAsDemoUserAsync();

        await Expect(homePage.Header.LogoutButton).ToBeVisibleAsync();
        await Expect(homePage.Header.AdminLink).Not.ToBeVisibleAsync();
    }

    [Test]
    public async Task Login_AsNewlySeededUser_Succeeds()
    {
        var user = await Seeder.CreateUserAsync("Нов Потребител");

        var homePage = await LoginAsAsync(user);

        await Expect(homePage.Header.LogoutButton).ToBeVisibleAsync();
    }

    [Test]
    public async Task RegisterLink_OnLoginPage_OpensRegistration()
    {
        var registerPage = await (await LoginPage.OpenAsync(Page, BaseUrl)).ClickRegisterLinkAsync();

        await Expect(registerPage.Heading).ToHaveTextAsync("Регистрация");
    }

    [TestCase(MyGroupsPage.Path, "Моите групи")]
    [TestCase(CreateGroupPage.Path, "Създай група")]
    public async Task ProtectedPage_AsGuest_ReturnsToItAfterLogin(string path, string heading)
    {
        await Page.GotoAsync(BaseUrl + path);
        var loginPage = new LoginPage(Page);
        await Expect(loginPage.Heading).ToHaveTextAsync("Вход");

        //The ReturnUrl brings the user back to the page they asked for
        await loginPage.LoginAsync(Credentials.DemoUserEmail, Credentials.DemoUserPassword);

        await Expect(Page).ToHaveURLAsync(new Regex(Regex.Escape(path) + "$"));
        await Expect(Page.Locator("main h1")).ToHaveTextAsync(heading);
    }
}
