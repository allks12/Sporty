using Sporty.E2ETests.Pages;
using Sporty.E2ETests.TestData;

namespace Sporty.E2ETests.Tests;

//Rights are checked on the server: a guest goes to the login page, a user without the Admin role gets 403
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class AccessControlTests : BaseTest
{
    [TestCase("/Admin")]
    [TestCase("/Admin/Users")]
    [TestCase("/Admin/Groups")]
    [TestCase("/Groups/Create")]
    [TestCase("/Groups/Mine")]
    public async Task ProtectedPage_AsGuest_RedirectsToLogin(string path)
    {
        await Page.GotoAsync(BaseUrl + path);

        await Expect(Page).ToHaveURLAsync(new Regex(Regex.Escape(LoginPage.Path + "?ReturnUrl=" + Uri.EscapeDataString(path))));
        await Expect(new LoginPage(Page).Heading).ToHaveTextAsync("Вход");
    }

    [TestCase("/Admin")]
    [TestCase("/Admin/Users")]
    [TestCase("/Admin/Groups")]
    public async Task AdminPage_AsRegularUser_IsForbidden(string path)
    {
        await LoginAsDemoUserAsync();

        var response = await Page.GotoAsync(BaseUrl + path);

        Assert.That(response!.Status, Is.EqualTo(403));
        await Expect(Page.Locator("main h1")).ToHaveCountAsync(0);
        await Expect(Page.Locator("table")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task AdminPage_AsAdmin_IsShown()
    {
        await LoginAsAdminAsync();

        var response = await Page.GotoAsync(BaseUrl + "/Admin");

        Assert.That(response!.Status, Is.EqualTo(200));
        await Expect(Page.Locator("main h1")).ToHaveTextAsync("Административен панел");
    }

    [Test]
    public async Task AfterLogout_ProtectedPage_RedirectsToLoginAgain()
    {
        var homePage = await LoginAsDemoUserAsync();
        await homePage.Header.LogoutAsync();

        await Page.GotoAsync(BaseUrl + MyGroupsPage.Path);

        await Expect(new LoginPage(Page).Heading).ToHaveTextAsync("Вход");
    }

    //Contacts are for the people in the group, a guest may see the group but not the phone numbers
    [Test]
    public async Task GroupDetails_AsGuest_DoesNotShowParticipantContacts()
    {
        const string phone = "0899 111 222";
        var organizer = await Seeder.CreateUserAsync("Организатор С Телефон", phone: phone);
        var groupId = await Seeder.CreateGroupAsync(organizer.Id, TestDataSeeder.UniqueFutureDate().ToDateTime(new TimeOnly(18, 0)));

        await Page.GotoAsync($"{BaseUrl}/Groups/Details/{groupId}");

        await Expect(Page.Locator("body")).Not.ToContainTextAsync(phone);
        await Expect(Page.Locator(".sporty-contacts-hidden").First).ToHaveTextAsync("За да видиш контактите, трябва да си член на групата.");
        await Expect(Page.Locator(".sporty-participant-contacts")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task GroupDetails_AsUserOutsideTheGroup_DoesNotShowParticipantContacts()
    {
        const string phone = "0899 333 444";
        var organizer = await Seeder.CreateUserAsync("Организатор С Телефон", phone: phone);
        var groupId = await Seeder.CreateGroupAsync(organizer.Id, TestDataSeeder.UniqueFutureDate().ToDateTime(new TimeOnly(18, 0)));
        await LoginAsNewUserAsync("Външен Потребител");

        await Page.GotoAsync($"{BaseUrl}/Groups/Details/{groupId}");

        await Expect(Page.Locator("body")).Not.ToContainTextAsync(phone);
        await Expect(Page.Locator(".sporty-contacts-hidden").First).ToHaveTextAsync("За да видиш контактите, трябва да си член на групата.");
        await Expect(Page.Locator(".sporty-participant-contacts")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task GroupDetails_AsMemberOfTheGroup_ShowsParticipantContacts()
    {
        const string phone = "0899 555 666";
        var organizer = await Seeder.CreateUserAsync("Организатор С Телефон", phone: phone);
        var member = await Seeder.CreateUserAsync("Участник");
        var groupId = await Seeder.CreateGroupAsync(organizer.Id, TestDataSeeder.UniqueFutureDate().ToDateTime(new TimeOnly(18, 0)), joinedUserId: member.Id);
        await LoginAsAsync(member);

        await Page.GotoAsync($"{BaseUrl}/Groups/Details/{groupId}");

        await Expect(Page.Locator(".sporty-participant-contacts")).ToContainTextAsync(phone);
        await Expect(Page.Locator(".sporty-contacts-hidden")).ToHaveCountAsync(0);
    }

    [TestCase("/")]
    [TestCase("/Groups")]
    public async Task PublicPage_AsGuest_IsOpen(string path)
    {
        var response = await Page.GotoAsync(BaseUrl + path);

        Assert.That(response!.Status, Is.EqualTo(200));
        await Expect(Page).Not.ToHaveURLAsync(new Regex(LoginPage.Path));
    }
}
