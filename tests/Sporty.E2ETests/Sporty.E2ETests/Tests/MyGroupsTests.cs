using Sporty.E2ETests.Pages;
using Sporty.E2ETests.TestData;

namespace Sporty.E2ETests.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class MyGroupsTests : BaseTest
{
    [Test]
    public async Task MyGroupsLink_InHeader_OpensThePage()
    {
        await LoginAsNewUserAsync();

        var myGroups = await (await OpenHomePageAsync()).Header.ClickMyGroupsAsync();

        await Expect(Page).ToHaveTitleAsync("Моите групи - Sporty.Web");
        await Expect(myGroups.Heading).ToHaveTextAsync("Моите групи");
    }

    [Test]
    public async Task NewUser_HasNoGroups()
    {
        await LoginAsNewUserAsync();

        var myGroups = await MyGroupsPage.OpenAsync(Page, BaseUrl);

        await Expect(myGroups.Heading).ToHaveTextAsync("Моите групи");
        await Expect(myGroups.GroupCards).ToHaveCountAsync(0);
    }

    [Test]
    public async Task MyGroups_ShowsOnlyGroupsTheUserOrganizes()
    {
        var user = await LoginAsNewUserAsync();
        var otherUser = await Seeder.CreateUserAsync("Друг");
        var day = TestDataSeeder.UniqueFutureDate();
        await Seeder.CreateGroupAsync(user.Id, day.ToDateTime(new TimeOnly(18, 0)), location: "Моята група");
        await Seeder.CreateGroupAsync(otherUser.Id, day.ToDateTime(new TimeOnly(18, 0)), location: "Чужда група");

        var myGroups = await MyGroupsPage.OpenAsync(Page, BaseUrl);

        await Expect(myGroups.GroupCard("Моята група")).ToBeVisibleAsync();
        await Expect(myGroups.GroupCard("Чужда група")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task MyGroups_ShowsParticipantCount()
    {
        var user = await LoginAsNewUserAsync();
        await Seeder.CreateGroupAsync(user.Id, TestDataSeeder.UniqueFutureDate().ToDateTime(new TimeOnly(18, 0)),
            location: "Трима души", maxMembers: 6, extraMembers: 2);

        var myGroups = await MyGroupsPage.OpenAsync(Page, BaseUrl);

        await Expect(myGroups.GroupParticipants("Трима души")).ToHaveTextAsync("Участници: 3 / 6");
    }

    [Test]
    public async Task MyGroups_AreSortedNewestDateFirst()
    {
        var user = await LoginAsNewUserAsync();
        var day = TestDataSeeder.UniqueFutureDate();
        await Seeder.CreateGroupAsync(user.Id, day.ToDateTime(new TimeOnly(9, 0)), location: "По-рано");
        await Seeder.CreateGroupAsync(user.Id, day.AddDays(2).ToDateTime(new TimeOnly(9, 0)), location: "По-късно");

        var myGroups = await MyGroupsPage.OpenAsync(Page, BaseUrl);

        await Expect(myGroups.GroupLocations).ToHaveTextAsync(["По-късно, Средец", "По-рано, Средец"]);
    }

    [Test]
    public async Task DeleteGroup_RemovesItFromMyGroupsAndSearch()
    {
        var user = await LoginAsNewUserAsync();
        var day = TestDataSeeder.UniqueFutureDate();
        var groupId = await Seeder.CreateGroupAsync(user.Id, day.ToDateTime(new TimeOnly(18, 0)), location: "За изтриване");

        var myGroups = await MyGroupsPage.OpenAsync(Page, BaseUrl);
        await myGroups.DeleteGroupAsync("За изтриване");

        await Expect(myGroups.Heading).ToHaveTextAsync("Моите групи");
        await Expect(myGroups.GroupCard("За изтриване")).ToHaveCountAsync(0);
        Assert.That(await Seeder.GroupExistsAsync(groupId), Is.False);

        var searchPage = await (await GroupsSearchPage.OpenAsync(Page, BaseUrl)).SearchByDateAsync(day);
        await Expect(searchPage.ResultCards).ToHaveCountAsync(0);
    }

    [Test]
    public async Task DeleteGroup_KeepsTheUsersOtherGroups()
    {
        var user = await LoginAsNewUserAsync();
        var day = TestDataSeeder.UniqueFutureDate();
        await Seeder.CreateGroupAsync(user.Id, day.ToDateTime(new TimeOnly(18, 0)), location: "Първа");
        await Seeder.CreateGroupAsync(user.Id, day.ToDateTime(new TimeOnly(20, 0)), location: "Втора");

        var myGroups = await MyGroupsPage.OpenAsync(Page, BaseUrl);
        await myGroups.DeleteGroupAsync("Първа");

        await Expect(myGroups.GroupCard("Първа")).ToHaveCountAsync(0);
        await Expect(myGroups.GroupCard("Втора")).ToBeVisibleAsync();
    }
}
