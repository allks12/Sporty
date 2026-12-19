using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sporty.Data.Contexts;
using Sporty.Data.Entities;
using Sporty.Data.Identity;
using Group = Sporty.Data.Entities.Group;

namespace Sporty.E2ETests.TestData;

public record TestUser(string Id, string Name, string Email, string Password);

//Arrange step for UI tests. All fixtures run in parallel against the same app, so the seeder hands out
//unique e-mails and unique game dates; a test that filters by its own date never sees other tests' groups.
public class TestDataSeeder
{
    public const string DefaultPassword = "Test123!";

    //Each test owns a block of days, so it may also use date + 1 or date + 2 without meeting another test
    private const int DaysPerTest = 5;
    private static int dayOffset = 30;

    private readonly IServiceProvider services;

    public TestDataSeeder(IServiceProvider services)
    {
        this.services = services;
    }

    public static DateOnly UniqueFutureDate() =>
        DateOnly.FromDateTime(DateTime.Today).AddDays(Interlocked.Add(ref dayOffset, DaysPerTest));

    public static string UniqueEmail(string prefix = "pw") => $"{prefix}-{Guid.NewGuid():N}@sporty.test";

    public async Task<TestUser> CreateUserAsync(string name = "Playwright Tester", string? email = null, string password = DefaultPassword, string? phone = null)
    {
        email ??= UniqueEmail();

        using var scope = services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = new ApplicationUser
        {
            Name = name,
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        EnsureSucceeded(await userManager.CreateAsync(user, password));
        EnsureSucceeded(await userManager.AddToRoleAsync(user, AppRoles.User));

        if (phone is not null)
        {
            var db = scope.ServiceProvider.GetRequiredService<SportyDbContext>();
            db.UserContacts.Add(new UserContact { UserId = user.Id, ContactType = "Phone", ContactValue = phone });
            await db.SaveChangesAsync();
        }

        return new TestUser(user.Id, name, email, password);
    }

    public async Task<int> CreateGroupAsync(
        string organizerId,
        DateTime startAt,
        int sportId = SportIds.Football,
        int districtId = DistrictIds.Sredets,
        string location = "Южен парк",
        int minMembers = 2,
        int maxMembers = 10,
        int extraMembers = 0,
        GroupStatus status = GroupStatus.Open,
        string? joinedUserId = null)
    {
        //Real accounts, because a user can be in a group only once
        var memberIds = new List<string> { organizerId };
        if (joinedUserId is not null)
        {
            memberIds.Add(joinedUserId);
        }
        for (var i = 0; i < extraMembers; i++)
        {
            memberIds.Add((await CreateUserAsync($"Member {i + 1}")).Id);
        }

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SportyDbContext>();

        var group = new Group
        {
            OrganizerId = organizerId,
            SportId = sportId,
            DistrictId = districtId,
            CustomLocation = location,
            StartAt = startAt,
            MinMembers = minMembers,
            MaxMembers = maxMembers,
            Status = status
        };
        foreach (var memberId in memberIds)
        {
            group.Members.Add(new GroupMember
            {
                UserId = memberId,
                JoinedAt = DateTime.UtcNow,
                ParticipantStatus = ParticipantStatus.Registered
            });
        }

        db.Groups.Add(group);
        await db.SaveChangesAsync();
        return group.GroupId;
    }

    public async Task<bool> GroupExistsAsync(int groupId)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SportyDbContext>();
        return await db.Groups.AnyAsync(g => g.GroupId == groupId);
    }

    public async Task<bool> IsUserDeletedAsync(string email)
    {
        using var scope = services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email);
        return user is { IsDeleted: true };
    }

    public async Task<bool> UserExistsAsync(string email)
    {
        using var scope = services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        return await userManager.FindByEmailAsync(email) is not null;
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}

//Ids of the HasData rows in SportConfiguration and DistrictConfiguration
public static class SportIds
{
    public const int Football = 1;
    public const int Basketball = 2;
    public const int Volleyball = 3;
    public const int Tennis = 4;
}

public static class DistrictIds
{
    public const int Sredets = 1;
    public const int KrasnoSelo = 2;
    public const int Lozenets = 9;
}
