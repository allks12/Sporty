using Sporty.E2ETests.Pages;
using Sporty.E2ETests.TestData;
using Sporty.E2ETests.Utils;

namespace Sporty.E2ETests.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class RegistrationTests : BaseTest
{
    [Test]
    public async Task RegisterLink_InHeader_OpensRegistrationForm()
    {
        var registerPage = await (await OpenHomePageAsync()).Header.ClickRegisterAsync();

        await Expect(Page).ToHaveTitleAsync("Регистрация - Sporty.Web");
        await Expect(registerPage.Heading).ToHaveTextAsync("Регистрация");
    }

    [Test]
    public async Task Register_WithValidData_SignsTheUserIn()
    {
        var email = TestDataSeeder.UniqueEmail("register");
        var registerPage = await RegisterPage.OpenAsync(Page, BaseUrl);

        var homePage = await registerPage.RegisterAsync("Иван Петров", email, "Sporty123!");

        await Expect(homePage.HeroHeading).ToBeVisibleAsync();
        await Expect(homePage.Header.LogoutButton).ToBeVisibleAsync();
        await Expect(homePage.Header.MyGroupsLink).ToBeVisibleAsync();
        await Expect(homePage.Header.AdminLink).Not.ToBeVisibleAsync();
        Assert.That(await Seeder.UserExistsAsync(email), Is.True);
    }

    [Test]
    public async Task Register_ThenLogoutAndLogin_WorksWithTheNewPassword()
    {
        var email = TestDataSeeder.UniqueEmail("relogin");
        var homePage = await (await RegisterPage.OpenAsync(Page, BaseUrl)).RegisterAsync("Мария Георгиева", email, "Sporty123!");

        homePage = await homePage.Header.LogoutAsync();
        homePage = await (await homePage.Header.ClickLoginAsync()).LoginAsync(email, "Sporty123!");

        await Expect(homePage.Header.LogoutButton).ToBeVisibleAsync();
    }

    [Test]
    public async Task Register_WithTakenEmail_ShowsErrorAndStaysOnForm()
    {
        var registerPage = await (await RegisterPage.OpenAsync(Page, BaseUrl))
            .RegisterExpectingErrorsAsync("Някой", Credentials.DemoUserEmail, "Sporty123!");

        //Identity reports the taken user name and the taken e-mail as two messages
        await Expect(registerPage.SummaryErrors.Filter(new() { HasTextString = "Email" })).ToContainTextAsync(Credentials.DemoUserEmail);
        await Expect(registerPage.Heading).ToHaveTextAsync("Регистрация");
        await Expect(registerPage.Header.LoginLink).ToBeVisibleAsync();
    }

    [Test]
    public async Task Register_WithoutContact_ShowsContactErrorAndCreatesNoUser()
    {
        var email = TestDataSeeder.UniqueEmail("nocontact");
        var registerPage = await (await RegisterPage.OpenAsync(Page, BaseUrl))
            .RegisterExpectingErrorsAsync("Иван", email, "Sporty123!", withContact: false);

        await Expect(registerPage.SummaryErrors).ToContainTextAsync(["Добави поне един контакт."]);
        await Expect(registerPage.Heading).ToHaveTextAsync("Регистрация");
        Assert.That(await Seeder.UserExistsAsync(email), Is.False);
    }

    [TestCase(null, "Different123!", "ConfirmPassword", TestName = "Register_WithMismatchedPasswords_ShowsConfirmPasswordError")]
    [TestCase("not-an-email", null, "Email", TestName = "Register_WithInvalidEmail_ShowsEmailError")]
    public async Task Register_WithInvalidField_ShowsErrorNextToIt(string? email, string? confirmPassword, string field)
    {
        var registerPage = await (await RegisterPage.OpenAsync(Page, BaseUrl))
            .RegisterExpectingErrorsAsync("Иван", email ?? TestDataSeeder.UniqueEmail(), "Sporty123!", confirmPassword);

        await Expect(registerPage.FieldError(field)).Not.ToBeEmptyAsync();
        await Expect(Page).ToHaveURLAsync(new Regex(RegisterPage.Path));
    }

    [Test]
    public async Task Register_WithEmptyForm_ShowsRequiredFieldErrors()
    {
        var registerPage = await (await RegisterPage.OpenAsync(Page, BaseUrl)).SubmitEmptyFormAsync();

        await Expect(registerPage.FieldError("Name")).Not.ToBeEmptyAsync();
        await Expect(registerPage.FieldError("Email")).Not.ToBeEmptyAsync();
        await Expect(registerPage.FieldError("Password")).Not.ToBeEmptyAsync();
    }

    [TestCase("abc")]       // shorter than 6 characters
    [TestCase("sporty123")] // no upper case letter and no symbol
    public async Task Register_WithWeakPassword_IsRejected(string password)
    {
        var email = TestDataSeeder.UniqueEmail();
        var registerPage = await (await RegisterPage.OpenAsync(Page, BaseUrl))
            .RegisterExpectingErrorsAsync("Иван", email, password);

        await Expect(registerPage.AllErrors.First).ToBeVisibleAsync();
        await Expect(registerPage.Heading).ToHaveTextAsync("Регистрация");
        Assert.That(await Seeder.UserExistsAsync(email), Is.False);
    }

    [Test]
    public async Task LoginLink_OnRegistrationForm_OpensLoginPage()
    {
        var loginPage = await (await RegisterPage.OpenAsync(Page, BaseUrl)).ClickLoginLinkAsync();

        await Expect(loginPage.Heading).ToHaveTextAsync("Вход");
    }
}
