namespace Sporty.E2ETests.TestData;

//Null means: leave the field empty
public record GroupFormData
{
    public string? Sport { get; init; } = "Футбол";
    public string? Title { get; init; } = "Playwright мач";
    public string? Address { get; init; } = $"Южен парк {Guid.NewGuid():N}";
    public string? District { get; init; } = "Лозенец";
    public bool Outdoors { get; init; } = true;
    public DateOnly? Date { get; init; } = TestDataSeeder.UniqueFutureDate();
    public TimeOnly? StartTime { get; init; } = new(18, 30);
    public TimeOnly? EndTime { get; init; } = new(20, 0);
    public int? MinMembers { get; init; } = 4;
    public int? MaxMembers { get; init; } = 10;

    public static GroupFormData Valid() => new();

    public static GroupFormData Empty() => new()
    {
        Sport = null, Title = null, Address = null, District = null,
        Date = null, StartTime = null, EndTime = null, MinMembers = null, MaxMembers = null
    };
}
