using Sporty.E2ETests.TestData;

namespace Sporty.E2ETests.Pages;

public class CreateGroupPage : BasePage
{
    public const string Path = "/Groups/Create";

    public CreateGroupPage(IPage page) : base(page) { }

    public static async Task<CreateGroupPage> OpenAsync(IPage page, string baseUrl)
    {
        await page.GotoAsync(baseUrl + Path);
        return new CreateGroupPage(page);
    }


    public ILocator ChooseVenueButton => Page.Locator("#choose-venue");
    public ILocator ChooseCustomButton => Page.Locator("#choose-custom");
    public ILocator VenueFields => Page.Locator("#venue-fields");
    public ILocator CustomFields => Page.Locator("#custom-fields");
    public ILocator VenueSelect => Page.Locator("#create-venue");
    public ILocator SlotSelect => Page.Locator("#create-slot");


    public ILocator SportSelect => Page.Locator("#create-sport");
    public ILocator TitleInput => Page.Locator("#create-title");
    public ILocator AddressInput => Page.Locator("#create-address");
    public ILocator DistrictSelect => Page.Locator("#create-district");
    public ILocator EnvironmentSelect => Page.Locator("#create-environment");
    public ILocator DateInput => Page.Locator("#create-date");
    public ILocator StartTimeInput => Page.Locator("#create-start");
    public ILocator EndTimeInput => Page.Locator("#create-end");
    public ILocator MinMembersInput => Page.Locator("#create-min-members");
    public ILocator MaxMembersInput => Page.Locator("#create-max-members");
    public ILocator SubmitButton => Page.Locator(".sporty-create-form button[type='submit']");

    public ILocator SportOptions => SportSelect.Locator("option");
    public ILocator DistrictOptions => DistrictSelect.Locator("option");


    public ILocator SummaryErrors => Page.Locator(".sporty-create-form [role='alert'] li");

    //Field names as in CreateGroupInput: SportId, CustomLocation, DistrictId, Date, StartTime, MinMembers, MaxMembers
    public ILocator FieldError(string field) => Page.Locator($"span[data-valmsg-for='{field}']");


    public async Task<CreateGroupPage> ChooseVenueAsync()
    {
        await ChooseVenueButton.ClickAsync();
        return this;
    }

    public async Task<CreateGroupPage> ChooseCustomLocationAsync()
    {
        await ChooseCustomButton.ClickAsync();
        return this;
    }

    public async Task<CreateGroupPage> SetMinMembersAsync(int count)
    {
        await MinMembersInput.FillAsync(count.ToString());
        return this;
    }

    public async Task<CreateGroupPage> FillOwnLocationFormAsync(GroupFormData data)
    {
        await ChooseCustomLocationAsync();
        if (data.Sport is not null) await SportSelect.SelectOptionAsync(new SelectOptionValue { Label = data.Sport });
        if (data.Title is not null) await TitleInput.FillAsync(data.Title);
        if (data.Address is not null) await AddressInput.FillAsync(data.Address);
        if (data.District is not null) await DistrictSelect.SelectOptionAsync(new SelectOptionValue { Label = data.District });
        await EnvironmentSelect.SelectOptionAsync(data.Outdoors ? "true" : "false");
        if (data.Date is not null) await DateInput.FillAsync(data.Date.Value.ToString("yyyy-MM-dd"));
        if (data.StartTime is not null) await StartTimeInput.FillAsync(data.StartTime.Value.ToString("HH:mm"));
        if (data.EndTime is not null) await EndTimeInput.FillAsync(data.EndTime.Value.ToString("HH:mm"));
        if (data.MinMembers is not null) await MinMembersInput.FillAsync(data.MinMembers.Value.ToString());
        if (data.MaxMembers is not null) await MaxMembersInput.FillAsync(data.MaxMembers.Value.ToString());
        return this;
    }

    public async Task<MyGroupsPage> SubmitAsync()
    {
        await SubmitButton.ClickAsync();
        await Page.WaitForURLAsync(url => new Uri(url).AbsolutePath == MyGroupsPage.Path);
        return new MyGroupsPage(Page);
    }

    public async Task<CreateGroupPage> SubmitExpectingErrorsAsync()
    {
        await SubmitPostAsync(SubmitButton);
        return this;
    }

    //The browser itself refuses the value (min="2" on the number input), so nothing would be sent
    public Task<bool> IsMinMembersRejectedByBrowserAsync() =>
        MinMembersInput.EvaluateAsync<bool>("input => !input.checkValidity()");
}
