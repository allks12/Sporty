using Sporty.Data.Entities;
using Sporty.E2ETests.Pages;
using Sporty.E2ETests.TestData;

namespace Sporty.E2ETests.Tests;

//Every test seeds its groups on its own date and filters by that date, so parallel tests do not see each other's data.
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class GroupSearchTests : BaseTest
{
    private const string NoResults = "Няма намерени игри по избраните филтри.";

    [Test]
    public async Task SearchPage_Opened_ShowsAllFilters()
    {
        var searchPage = await GroupsSearchPage.OpenAsync(Page, BaseUrl);

        await Expect(Page).ToHaveTitleAsync("Търсене на игри - Sporty.Web");
        await Expect(searchPage.Heading).ToHaveTextAsync("Търсене на игри");
        await Expect(searchPage.SportSelect.Locator("option:checked")).ToHaveTextAsync("Всички спортове");
        await Expect(searchPage.DistrictSelect.Locator("option:checked")).ToHaveTextAsync("Всички райони");
        await Expect(searchPage.OnlyFreePlacesCheckbox).Not.ToBeCheckedAsync();
        await Expect(searchPage.LocationTypeOptions).ToHaveTextAsync(["Всички места", "Регистрирано игрище", "Собствена локация"]);
    }

    [Test]
    public async Task SportFilter_ListsEverySeededSport()
    {
        var searchPage = await GroupsSearchPage.OpenAsync(Page, BaseUrl);

        await Expect(searchPage.SportOptions).ToHaveCountAsync(11); // "Всички спортове" + 10 sports
        await Expect(searchPage.SportOptions.Filter(new() { HasTextString = "Футбол" })).ToHaveCountAsync(1);
        await Expect(searchPage.SportOptions.Filter(new() { HasTextString = "Волейбол" })).ToHaveCountAsync(1);
    }

    [Test]
    public async Task DistrictFilter_ListsSofiaDistricts()
    {
        var searchPage = await GroupsSearchPage.OpenAsync(Page, BaseUrl);

        await Expect(searchPage.DistrictOptions).ToHaveCountAsync(25); // "Всички райони" + 24 districts
        await Expect(searchPage.DistrictOptions.Filter(new() { HasTextString = "Лозенец" })).ToHaveCountAsync(1);
    }

    [Test]
    public async Task FilterByDate_ShowsOnlyGroupsOnThatDay()
    {
        var organizer = await Seeder.CreateUserAsync();
        var day = TestDataSeeder.UniqueFutureDate();
        await Seeder.CreateGroupAsync(organizer.Id, day.ToDateTime(new TimeOnly(18, 0)), location: "Борисова градина");
        await Seeder.CreateGroupAsync(organizer.Id, day.AddDays(1).ToDateTime(new TimeOnly(18, 0)), location: "Други ден");

        var searchPage = await (await GroupsSearchPage.OpenAsync(Page, BaseUrl)).SearchByDateAsync(day);

        await Expect(searchPage.ResultLocations).ToHaveTextAsync(["Борисова градина"]);
        await Expect(searchPage.ResultsStatus).ToHaveTextAsync("Намерени игри: 1");
    }

    [Test]
    public async Task ResultCard_ShowsSportDistrictTimeAndPlaces()
    {
        var organizer = await Seeder.CreateUserAsync();
        var day = TestDataSeeder.UniqueFutureDate();
        await Seeder.CreateGroupAsync(organizer.Id, day.ToDateTime(new TimeOnly(19, 30)),
            sportId: SportIds.Basketball, districtId: DistrictIds.Lozenets, location: "Зала Лозенец",
            minMembers: 4, maxMembers: 8, extraMembers: 2);

        var searchPage = await (await GroupsSearchPage.OpenAsync(Page, BaseUrl)).SearchByDateAsync(day);
        var card = searchPage.CardAt("Зала Лозенец");

        await Expect(searchPage.ResultCards).ToHaveCountAsync(1);
        await Expect(card.Sport).ToHaveTextAsync("Баскетбол");
        await Expect(card.Status).ToHaveTextAsync("Отворена");
        await Expect(card.Title).ToHaveTextAsync("Баскетбол — Лозенец");
        await Expect(card.StartsAt).ToHaveTextAsync($"{day:dd.MM.yyyy} • 19:30");
        await Expect(card.Limits).ToHaveTextAsync("Минимум 4 • Максимум 8");
        await Expect(card.Participants).ToHaveTextAsync("3 от 8 участници");
        await Expect(card.FreePlaces).ToHaveTextAsync("Свободни места: 5");
    }

    [Test]
    public async Task CombinedFilters_ReturnOnlyGroupsMatchingAll()
    {
        var organizer = await Seeder.CreateUserAsync();
        var day = TestDataSeeder.UniqueFutureDate();
        var at = day.ToDateTime(new TimeOnly(10, 0));
        await Seeder.CreateGroupAsync(organizer.Id, at, SportIds.Volleyball, DistrictIds.KrasnoSelo, "Съвпада");
        await Seeder.CreateGroupAsync(organizer.Id, at, SportIds.Volleyball, DistrictIds.Sredets, "Друг район");
        await Seeder.CreateGroupAsync(organizer.Id, at, SportIds.Tennis, DistrictIds.KrasnoSelo, "Друг спорт");

        var searchPage = await GroupsSearchPage.OpenAsync(Page, BaseUrl);
        await searchPage.FilterByDateAsync(day);
        await searchPage.FilterBySportAsync("Волейбол");
        await searchPage.FilterByDistrictAsync("Красно село");
        await searchPage.SearchAsync();

        await Expect(searchPage.ResultLocations).ToHaveTextAsync(["Съвпада"]);
    }

    [Test]
    public async Task Filters_AfterSearch_KeepTheChosenValues()
    {
        var day = TestDataSeeder.UniqueFutureDate();

        var searchPage = await GroupsSearchPage.OpenAsync(Page, BaseUrl);
        await searchPage.FilterByDateAsync(day);
        await searchPage.FilterBySportAsync("Тенис");
        await searchPage.OnlyWithFreePlacesAsync();
        await searchPage.SearchAsync();

        await Expect(searchPage.SportSelect.Locator("option:checked")).ToHaveTextAsync("Тенис");
        await Expect(searchPage.DateInput).ToHaveValueAsync(day.ToString("yyyy-MM-dd"));
        await Expect(searchPage.OnlyFreePlacesCheckbox).ToBeCheckedAsync();
    }

    [Test]
    public async Task OnlyFreePlaces_HidesFullGroups()
    {
        var organizer = await Seeder.CreateUserAsync();
        var day = TestDataSeeder.UniqueFutureDate();
        var at = day.ToDateTime(new TimeOnly(20, 0));
        await Seeder.CreateGroupAsync(organizer.Id, at, location: "Пълна група", maxMembers: 2, extraMembers: 1);
        await Seeder.CreateGroupAsync(organizer.Id, at, location: "Има места", maxMembers: 6);

        var searchPage = await (await GroupsSearchPage.OpenAsync(Page, BaseUrl)).SearchByDateAsync(day);
        await Expect(searchPage.ResultCards).ToHaveCountAsync(2);

        await searchPage.OnlyWithFreePlacesAsync();
        await searchPage.SearchAsync();

        await Expect(searchPage.ResultLocations).ToHaveTextAsync(["Има места"]);
    }

    [Test]
    public async Task LocationTypeVenue_HidesOwnLocationGroups()
    {
        var organizer = await Seeder.CreateUserAsync();
        var day = TestDataSeeder.UniqueFutureDate();
        await Seeder.CreateGroupAsync(organizer.Id, day.ToDateTime(new TimeOnly(9, 0)), location: "Собствено място");

        var searchPage = await GroupsSearchPage.OpenAsync(Page, BaseUrl);
        await searchPage.FilterByDateAsync(day);
        await searchPage.FilterByLocationTypeAsync(LocationTypeFilter.Custom);
        await searchPage.SearchAsync();
        await Expect(searchPage.ResultCards).ToHaveCountAsync(1);

        await searchPage.FilterByLocationTypeAsync(LocationTypeFilter.Venue);
        await searchPage.SearchAsync();

        await Expect(searchPage.ResultCards).ToHaveCountAsync(0);
        await Expect(searchPage.ResultsStatus).ToHaveTextAsync(NoResults);
    }

    [TestCase(GroupStatus.Cancelled)]
    [TestCase(GroupStatus.Completed)]
    public async Task ClosedGroups_AreNotShown(GroupStatus status)
    {
        var organizer = await Seeder.CreateUserAsync();
        var day = TestDataSeeder.UniqueFutureDate();
        await Seeder.CreateGroupAsync(organizer.Id, day.ToDateTime(new TimeOnly(18, 0)), status: status);

        var searchPage = await (await GroupsSearchPage.OpenAsync(Page, BaseUrl)).SearchByDateAsync(day);

        await Expect(searchPage.ResultsStatus).ToHaveTextAsync(NoResults);
        await Expect(searchPage.ResultCards).ToHaveCountAsync(0);
    }

    [Test]
    public async Task PastGroups_AreNotShown()
    {
        var organizer = await Seeder.CreateUserAsync();
        var pastDay = DateOnly.FromDateTime(DateTime.Today).AddDays(-3);
        var location = $"Минала игра {Guid.NewGuid():N}";
        await Seeder.CreateGroupAsync(organizer.Id, pastDay.ToDateTime(new TimeOnly(18, 0)), location: location);

        var searchPage = await (await GroupsSearchPage.OpenAsync(Page, BaseUrl)).SearchByDateAsync(pastDay);

        await Expect(searchPage.CardAt(location).Root).ToHaveCountAsync(0);
    }

    [Test]
    public async Task NoMatches_ShowsEmptyMessage()
    {
        var searchPage = await (await GroupsSearchPage.OpenAsync(Page, BaseUrl)).SearchByDateAsync(TestDataSeeder.UniqueFutureDate());

        await Expect(searchPage.ResultsStatus).ToHaveTextAsync(NoResults);
        await Expect(searchPage.PagerText).Not.ToBeVisibleAsync();
    }

    [Test]
    public async Task MoreThanNineResults_ArePagedAndNextPageShowsTheRest()
    {
        var organizer = await Seeder.CreateUserAsync();
        var day = TestDataSeeder.UniqueFutureDate();
        for (var hour = 8; hour < 19; hour++) // 11 groups, the page size is 9
        {
            await Seeder.CreateGroupAsync(organizer.Id, day.ToDateTime(new TimeOnly(hour, 0)), location: $"Час {hour}");
        }

        var searchPage = await (await GroupsSearchPage.OpenAsync(Page, BaseUrl)).SearchByDateAsync(day);

        await Expect(searchPage.ResultsStatus).ToHaveTextAsync("Намерени игри: 11");
        await Expect(searchPage.ResultCards).ToHaveCountAsync(9);
        await Expect(searchPage.PagerText).ToHaveTextAsync("Страница 1 от 2");
        await Expect(searchPage.PreviousPageButton).Not.ToBeVisibleAsync();

        await searchPage.GoToNextPageAsync();

        await Expect(searchPage.PagerText).ToHaveTextAsync("Страница 2 от 2");
        await Expect(searchPage.ResultLocations).ToHaveTextAsync(["Час 17", "Час 18"]);
        await Expect(searchPage.NextPageButton).Not.ToBeVisibleAsync();

        await searchPage.GoToPreviousPageAsync();

        await Expect(searchPage.PagerText).ToHaveTextAsync("Страница 1 от 2");
    }

    [Test]
    public async Task Results_AreSortedByStartTime()
    {
        var organizer = await Seeder.CreateUserAsync();
        var day = TestDataSeeder.UniqueFutureDate();
        await Seeder.CreateGroupAsync(organizer.Id, day.ToDateTime(new TimeOnly(21, 0)), location: "Късно");
        await Seeder.CreateGroupAsync(organizer.Id, day.ToDateTime(new TimeOnly(7, 0)), location: "Рано");

        var searchPage = await (await GroupsSearchPage.OpenAsync(Page, BaseUrl)).SearchByDateAsync(day);

        await Expect(searchPage.ResultLocations).ToHaveTextAsync(["Рано", "Късно"]);
    }

    [Test]
    public async Task InvalidFilterInUrl_ShowsError()
    {
        var searchPage = await GroupsSearchPage.OpenAsync(Page, BaseUrl, "?Filter.Page=0");

        await Expect(searchPage.Errors).ToHaveTextAsync("Невалидни филтри за търсене.");
    }
}
