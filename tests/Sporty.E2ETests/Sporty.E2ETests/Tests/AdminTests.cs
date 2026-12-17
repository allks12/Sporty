using Sporty.E2ETests.Pages;
using Sporty.E2ETests.Pages.Admin;
using Sporty.E2ETests.TestData;
using Sporty.E2ETests.Utils;

namespace Sporty.E2ETests.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class AdminTests : BaseTest
{
    [Test]
    public async Task AdminLink_OpensDashboardWithUsersAndGroups()
    {
        var dashboard = await (await LoginAsAdminAsync()).Header.ClickAdminAsync();

        await Expect(Page).ToHaveTitleAsync("Административен панел - Sporty Администрация");
        await Expect(dashboard.Heading).ToHaveTextAsync("Административен панел");
        await Expect(dashboard.MenuItems).ToHaveTextAsync(["Потребители", "Игрища", "Свободни часове", "Групи"]);
    }

    [Test]
    public async Task UsersPage_ListsSeededAccounts()
    {
        await LoginAsAdminAsync();

        var usersPage = await (await AdminDashboardPage.OpenAsync(Page, BaseUrl)).OpenUsersAsync();

        await Expect(usersPage.Heading).ToHaveTextAsync("Потребители");
        await Expect(usersPage.UserRow(Credentials.AdminEmail)).ToBeVisibleAsync();
        await Expect(usersPage.UserRow(Credentials.DemoUserEmail)).ToBeVisibleAsync();
    }

    [Test]
    public async Task UsersPage_AdminCannotDeleteThemselves()
    {
        await LoginAsAdminAsync();

        var usersPage = await AdminUsersPage.OpenAsync(Page, BaseUrl);

        await Expect(usersPage.UserRow(Credentials.AdminEmail)).ToBeVisibleAsync();
        await Expect(usersPage.DeleteButton(Credentials.AdminEmail)).ToHaveCountAsync(0);
        await Expect(usersPage.DeleteButton(Credentials.DemoUserEmail)).ToBeVisibleAsync();
    }

    [Test]
    public async Task DeleteUser_RemovesThemFromTheList()
    {
        var user = await Seeder.CreateUserAsync("За изтриване");
        await LoginAsAdminAsync();

        var usersPage = await AdminUsersPage.OpenAsync(Page, BaseUrl);
        await usersPage.DeleteUserAsync(user.Email);

        await Expect(usersPage.Heading).ToHaveTextAsync("Потребители");
        await Expect(usersPage.UserRow(user.Email)).ToHaveCountAsync(0);
        Assert.That(await Seeder.IsUserDeletedAsync(user.Email), Is.True);
    }

    [Test]
    public async Task DeletedUser_CannotLogIn()
    {
        var user = await Seeder.CreateUserAsync("Нарушител");
        await LoginAsAdminAsync();
        var usersPage = await AdminUsersPage.OpenAsync(Page, BaseUrl);
        await usersPage.DeleteUserAsync(user.Email);
        await usersPage.LogoutAsync();

        var loginPage = await (await LoginPage.OpenAsync(Page, BaseUrl)).LoginExpectingErrorAsync(user.Email, user.Password);

        await Expect(loginPage.SummaryErrors).ToHaveTextAsync("Invalid login attempt.");
        await Expect(loginPage.Header.LoginLink).ToBeVisibleAsync();
    }

    [Test]
    public async Task GroupsPage_ListsGroupsWithOrganizer()
    {
        var organizer = await Seeder.CreateUserAsync("Организатор Тест");
        var location = $"Админ група {Guid.NewGuid():N}";
        var startAt = TestDataSeeder.UniqueFutureDate().ToDateTime(new TimeOnly(17, 15));
        await Seeder.CreateGroupAsync(organizer.Id, startAt, sportId: SportIds.Basketball, location: location);
        await LoginAsAdminAsync();

        var groupsPage = await (await AdminDashboardPage.OpenAsync(Page, BaseUrl)).OpenGroupsAsync();

        await Expect(groupsPage.Heading).ToHaveTextAsync("Групи");
        await Expect(groupsPage.GroupSport(location)).ToHaveTextAsync("Баскетбол");
        await Expect(groupsPage.GroupOrganizer(location)).ToHaveTextAsync("Организатор Тест");
        await Expect(groupsPage.GroupStart(location)).ToHaveTextAsync(startAt.ToString("dd.MM • HH:mm"));
    }

    [Test]
    public async Task DeleteGroup_RemovesAnyUsersGroup()
    {
        var organizer = await Seeder.CreateUserAsync();
        var location = $"Нарушение {Guid.NewGuid():N}";
        var groupId = await Seeder.CreateGroupAsync(organizer.Id,
            TestDataSeeder.UniqueFutureDate().ToDateTime(new TimeOnly(18, 0)), location: location);
        await LoginAsAdminAsync();

        var groupsPage = await AdminGroupsPage.OpenAsync(Page, BaseUrl);
        await groupsPage.DeleteGroupAsync(location);

        await Expect(groupsPage.Heading).ToHaveTextAsync("Групи");
        await Expect(groupsPage.GroupRow(location)).ToHaveCountAsync(0);
        Assert.That(await Seeder.GroupExistsAsync(groupId), Is.False);
    }

    [Test]
    public async Task Admin_CanStillUseUserFeatures()
    {
        await LoginAsAdminAsync();

        var createPage = await CreateGroupPage.OpenAsync(Page, BaseUrl);
        await Expect(createPage.Heading).ToHaveTextAsync("Създай група");

        var myGroups = await MyGroupsPage.OpenAsync(Page, BaseUrl);
        await Expect(myGroups.Heading).ToHaveTextAsync("Моите групи");
    }
}
