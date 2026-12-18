using Sporty.E2ETests.Pages;
using Sporty.E2ETests.TestData;

namespace Sporty.E2ETests.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class CreateGroupTests : BaseTest
{
    [Test]
    public async Task CreatePage_Opened_StartsWithOwnLocation()
    {
        await LoginAsNewUserAsync();

        var createPage = await CreateGroupPage.OpenAsync(Page, BaseUrl);

        await Expect(createPage.Heading).ToHaveTextAsync("Създай група");
        await Expect(createPage.ChooseCustomButton).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(createPage.CustomFields).ToBeVisibleAsync();
        await Expect(createPage.VenueFields).Not.ToBeVisibleAsync();
    }

    [Test]
    public async Task LocationToggle_SwitchesBetweenVenueAndOwnLocation()
    {
        await LoginAsNewUserAsync();
        var createPage = await CreateGroupPage.OpenAsync(Page, BaseUrl);

        await createPage.ChooseVenueAsync();

        await Expect(createPage.ChooseVenueButton).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(createPage.VenueSelect).ToBeVisibleAsync();
        await Expect(createPage.SlotSelect).ToBeVisibleAsync();
        await Expect(createPage.CustomFields).Not.ToBeVisibleAsync();

        await createPage.ChooseCustomLocationAsync();

        await Expect(createPage.ChooseCustomButton).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(createPage.CustomFields).ToBeVisibleAsync();
        await Expect(createPage.VenueFields).Not.ToBeVisibleAsync();
    }

    [Test]
    public async Task CreateForm_ListsSportsAndDistricts()
    {
        await LoginAsNewUserAsync();
        var createPage = await CreateGroupPage.OpenAsync(Page, BaseUrl);

        await Expect(createPage.SportOptions.Filter(new() { HasTextString = "Футбол" })).ToHaveCountAsync(1);
        await Expect(createPage.DistrictOptions.Filter(new() { HasTextString = "Лозенец" })).ToHaveCountAsync(1);
    }

    [Test]
    public async Task CreateGroup_WithValidData_OpensMyGroupsWithTheNewGroup()
    {
        await LoginAsNewUserAsync();
        var data = GroupFormData.Valid() with { Sport = "Волейбол", District = "Лозенец", MaxMembers = 12 };

        var createPage = await CreateGroupPage.OpenAsync(Page, BaseUrl);
        await createPage.FillOwnLocationFormAsync(data);
        var myGroups = await createPage.SubmitAsync();

        await Expect(myGroups.Heading).ToHaveTextAsync("Моите групи");
        await Expect(myGroups.GroupCards).ToHaveCountAsync(1);
        await Expect(myGroups.GroupHeading(data.Address!)).ToHaveTextAsync("Волейбол — Лозенец");
        await Expect(myGroups.GroupDateTime(data.Address!)).ToHaveTextAsync($"{data.Date:dd.MM.yyyy} • 18:30");
        await Expect(myGroups.GroupLocation(data.Address!)).ToHaveTextAsync(data.Address!);
        await Expect(myGroups.GroupParticipants(data.Address!)).ToHaveTextAsync("1 от 12 участници"); // the organizer counts
    }

    [Test]
    public async Task CreatedGroup_AppearsInSearch()
    {
        await LoginAsNewUserAsync();
        var data = GroupFormData.Valid() with { Sport = "Тенис", MinMembers = 2, MaxMembers = 4 };
        var createPage = await CreateGroupPage.OpenAsync(Page, BaseUrl);
        await createPage.FillOwnLocationFormAsync(data);
        await createPage.SubmitAsync();

        var searchPage = await (await GroupsSearchPage.OpenAsync(Page, BaseUrl)).SearchByDateAsync(data.Date!.Value);
        var card = searchPage.CardAt(data.Address!);

        await Expect(card.Sport).ToHaveTextAsync("Тенис");
        await Expect(card.Participants).ToHaveTextAsync("1 от 4 участници");
        await Expect(card.FreePlaces).ToHaveTextAsync("Свободни места: 3");
    }

    [Test]
    public async Task CreateGroup_MaxBelowMin_ShowsErrorAndKeepsTheForm()
    {
        await LoginAsNewUserAsync();
        var data = GroupFormData.Valid() with { MinMembers = 8, MaxMembers = 4 };

        var createPage = await CreateGroupPage.OpenAsync(Page, BaseUrl);
        await createPage.FillOwnLocationFormAsync(data);
        await createPage.SubmitExpectingErrorsAsync();

        await Expect(createPage.SummaryErrors).ToHaveTextAsync("Максималният брой не може да е по-малък от минималния.");
        await Expect(createPage.Heading).ToHaveTextAsync("Създай група");
        await Expect(createPage.AddressInput).ToHaveValueAsync(data.Address!);
    }

    [Test]
    public async Task CreateGroup_WithEmptyForm_ShowsRequiredFieldErrors()
    {
        await LoginAsNewUserAsync();

        var createPage = await CreateGroupPage.OpenAsync(Page, BaseUrl);
        await createPage.FillOwnLocationFormAsync(GroupFormData.Empty());
        await createPage.SubmitExpectingErrorsAsync();

        await Expect(createPage.FieldError("SportId")).ToHaveTextAsync("Избери спорт.");
        await Expect(createPage.FieldError("CustomLocation")).ToHaveTextAsync("Въведи локация.");
        await Expect(createPage.FieldError("DistrictId")).ToHaveTextAsync("Избери район.");
        await Expect(createPage.FieldError("Date")).ToHaveTextAsync("Избери дата.");
        await Expect(createPage.FieldError("StartTime")).ToHaveTextAsync("Избери начален час.");
        await Expect(createPage.FieldError("MinMembers")).ToHaveTextAsync("Въведи минимален брой.");
        await Expect(createPage.FieldError("MaxMembers")).ToHaveTextAsync("Въведи максимален брой.");
    }

    [Test]
    public async Task CreateGroup_WithoutAddress_ShowsLocationError()
    {
        await LoginAsNewUserAsync();
        var data = GroupFormData.Valid() with { Address = null };

        var createPage = await CreateGroupPage.OpenAsync(Page, BaseUrl);
        await createPage.FillOwnLocationFormAsync(data);
        await createPage.SubmitExpectingErrorsAsync();

        await Expect(createPage.FieldError("CustomLocation")).ToHaveTextAsync("Въведи локация.");
        await Expect(createPage.FieldError("SportId")).ToBeEmptyAsync();
    }

    [Test]
    public async Task MinMembersBelowTwo_IsRejectedByTheBrowser()
    {
        await LoginAsNewUserAsync();
        var createPage = await CreateGroupPage.OpenAsync(Page, BaseUrl);

        await createPage.SetMinMembersAsync(1);

        Assert.That(await createPage.IsMinMembersRejectedByBrowserAsync(), Is.True);
    }

    [Test]
    public async Task CreateGroupButton_OnMyGroups_OpensTheForm()
    {
        await LoginAsNewUserAsync();

        var createPage = await (await MyGroupsPage.OpenAsync(Page, BaseUrl)).ClickCreateGroupAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/Groups/Create$"));
        await Expect(createPage.Heading).ToHaveTextAsync("Създай група");
    }
}
