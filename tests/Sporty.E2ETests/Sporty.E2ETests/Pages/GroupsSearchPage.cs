using Sporty.E2ETests.Pages.Components;

namespace Sporty.E2ETests.Pages;

public enum LocationTypeFilter
{
    All,
    Venue,
    Custom
}

public class GroupsSearchPage : BasePage
{
    public const string Path = "/Groups";

    public GroupsSearchPage(IPage page) : base(page) { }

    public static async Task<GroupsSearchPage> OpenAsync(IPage page, string baseUrl, string query = "")
    {
        await page.GotoAsync(baseUrl + Path + query);
        return new GroupsSearchPage(page);
    }


    //Scoped to the filter form: the pager form repeats the same ids in hidden inputs
    public ILocator FilterForm => Page.Locator(".sporty-search-form");
    public ILocator SportSelect => FilterForm.Locator("#Filter_SportId");
    public ILocator DateInput => FilterForm.Locator("#Filter_Date");
    public ILocator DistrictSelect => FilterForm.Locator("#Filter_DistrictId");
    public ILocator LocationTypeSelect => FilterForm.Locator("#Filter_LocationType");
    public ILocator OnlyFreePlacesCheckbox => FilterForm.Locator("#Filter_OnlyAvailablePlaces[type='checkbox']");
    public ILocator SearchButton => FilterForm.Locator("button[type='submit']");

    public ILocator SportOptions => SportSelect.Locator("option");
    public ILocator DistrictOptions => DistrictSelect.Locator("option");
    public ILocator LocationTypeOptions => LocationTypeSelect.Locator("option");


    public ILocator ResultsStatus => Page.Locator("#search-results p[role='status']");
    public ILocator Errors => Page.Locator("#search-results [role='alert'] p");
    public ILocator ResultCards => Page.Locator("#search-results .sporty-game-card");
    public ILocator ResultLocations => ResultCards.Locator(".sporty-game-location");

    public SearchResultCard Card(int index) => new(ResultCards.Nth(index));

    public SearchResultCard CardAt(string location) =>
        new(ResultCards.Filter(new() { Has = Page.Locator(".sporty-game-location", new() { HasTextString = location }) }));


    public ILocator PagerText => Page.Locator("#search-results form span");
    public ILocator NextPageButton => Page.Locator("#search-results button[name='Filter.Page']", new() { HasTextString = "Следваща" });
    public ILocator PreviousPageButton => Page.Locator("#search-results button[name='Filter.Page']", new() { HasTextString = "Предишна" });


    public async Task<GroupsSearchPage> FilterBySportAsync(string sportName)
    {
        await SportSelect.SelectOptionAsync(new SelectOptionValue { Label = sportName });
        return this;
    }

    public async Task<GroupsSearchPage> FilterByDateAsync(DateOnly date)
    {
        await DateInput.FillAsync(date.ToString("yyyy-MM-dd"));
        return this;
    }

    public async Task<GroupsSearchPage> FilterByDistrictAsync(string districtName)
    {
        await DistrictSelect.SelectOptionAsync(new SelectOptionValue { Label = districtName });
        return this;
    }

    public async Task<GroupsSearchPage> FilterByLocationTypeAsync(LocationTypeFilter type)
    {
        await LocationTypeSelect.SelectOptionAsync(type.ToString());
        return this;
    }

    public async Task<GroupsSearchPage> OnlyWithFreePlacesAsync(bool onlyFree = true)
    {
        await OnlyFreePlacesCheckbox.SetCheckedAsync(onlyFree);
        return this;
    }

    public async Task<GroupsSearchPage> SearchAsync()
    {
        await ClickAndWaitForNewUrlAsync(SearchButton);
        return this;
    }

    public async Task<GroupsSearchPage> SearchByDateAsync(DateOnly date)
    {
        await FilterByDateAsync(date);
        return await SearchAsync();
    }

    public async Task<GroupsSearchPage> GoToNextPageAsync()
    {
        await ClickAndWaitForNewUrlAsync(NextPageButton);
        return this;
    }

    public async Task<GroupsSearchPage> GoToPreviousPageAsync()
    {
        await ClickAndWaitForNewUrlAsync(PreviousPageButton);
        return this;
    }
}
