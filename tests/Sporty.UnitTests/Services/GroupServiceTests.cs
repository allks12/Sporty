using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Sporty.Data.Contexts;
using Sporty.Data.Entities;
using Sporty.Services.Common;
using Sporty.Services.Groups;
using Sporty.Services.Notifications;

namespace Sporty.UnitTests.Services;

public class GroupServiceTests {
    private const string Organizer = "organizer-id";
    private const string OtherUser = "other-id";

    //Fixed clock, so the date-based rules give the same result on every run
    private static readonly DateTimeOffset Now = new(2026, 11, 8, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now.DateTime);

    private static SportyDbContext CreateDb() {
        var options = new DbContextOptionsBuilder<SportyDbContext>()
            .UseInMemoryDatabase($"group-service-tests-{Guid.NewGuid()}")
            .Options;

        var db = new SportyDbContext(options);
        db.Database.EnsureCreated(); //adds the seeded sports and districts
        return db;
    }

    private static GroupService CreateService(SportyDbContext db) =>
        new(db, new FakeTimeProvider(Now), new NotificationService(db, new FakeTimeProvider(Now)));

    private static CreateGroupInput ValidInput() => new() {
        SportId = 1,
        CustomLocation = "  South Park, basketball court ",
        DistrictId = 9,
        Date = Today.AddDays(2),
        StartTime = new TimeOnly(18, 30),
        EndTime = new TimeOnly(19, 30),
        MinMembers = 4,
        MaxMembers = 10
    };

    [Theory]
    [InlineData(4, 6, 1, 0)] 
    [InlineData(4, 6, 2, 2)] 
    [InlineData(5, 6, 1, 1)] 
    [InlineData(4, 5, 2, 0)] 
    public void GetEvenGroupAdmissionCount_RespectsPairsAndCapacity(
    int registeredCount, int maxMembers, int waitingCount, int expected)
    {
        var actual = ParticipationRules.GetEvenGroupAdmissionCount(
            registeredCount, maxMembers, waitingCount);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public async Task Create_SavesOpenGroup_WithTheOrganizerAsMember() {
        using var db = CreateDb();
        var service = CreateService(db);

        var result = await service.CreateAsync(Organizer, ValidInput());

        Assert.True(result.Succeeded);
        var group = await db.Groups.Include(g => g.Members).SingleAsync();
        Assert.Equal(Organizer, group.OrganizerId);
        Assert.Equal(GroupStatus.Open, group.Status);
        Assert.Equal("South Park, basketball court", group.CustomLocation);
        Assert.Equal(Today.AddDays(2).ToDateTime(new TimeOnly(18, 30)), group.StartAt);
        var member = Assert.Single(group.Members);
        Assert.Equal(Organizer, member.UserId);
        Assert.Equal(ParticipantStatus.Registered, member.ParticipantStatus);
    }

    [Fact]
    public async Task Create_MaxBelowMin_IsRejected() {
        using var db = CreateDb();
        var service = CreateService(db);
        var input = ValidInput();
        input.MinMembers = 8;
        input.MaxMembers = 5;

        var result = await service.CreateAsync(Organizer, input);

        Assert.Equal(ErrorCode.Validation, result.ErrorCode);
    }

    [Fact]
    public async Task ListOrganizedBy_ReturnsOnlyTheUsersGroups() {
        using var db = CreateDb();
        var service = CreateService(db);
        await service.CreateAsync(Organizer, ValidInput());
        await service.CreateAsync(OtherUser, ValidInput());

        var groups = await service.ListByOrganizerAsync(Organizer);

        Assert.Equal(Organizer, Assert.Single(groups).OrganizerId);
    }

    //The organizer may delete their own group, an admin may delete any group
    [Theory]
    [InlineData(Organizer, false)]
    [InlineData("admin-id", true)]
    public async Task Delete_ByOrganizerOrAdmin_RemovesGroupAndMembers(string userId, bool isAdmin) {
        using var db = CreateDb();
        var service = CreateService(db);
        var created = await service.CreateAsync(Organizer, ValidInput());

        var result = await service.DeleteAsync(created.Value, userId, isAdmin);

        Assert.True(result.Succeeded);
        Assert.Empty(db.Groups);
        Assert.Empty(db.GroupMembers);
    }

    [Fact]
    public async Task Delete_ByAnotherUser_IsForbidden() {
        using var db = CreateDb();
        var service = CreateService(db);
        var created = await service.CreateAsync(Organizer, ValidInput());

        var result = await service.DeleteAsync(created.Value, OtherUser, isAdmin: false);

        Assert.Equal(ErrorCode.Forbidden, result.ErrorCode);
        Assert.Single(db.Groups);
    }

    [Fact]
    public async Task Delete_UnknownGroup_IsNotFound() {
        using var db = CreateDb();
        var service = CreateService(db);

        var result = await service.DeleteAsync(42, Organizer, isAdmin: false);

        Assert.Equal(ErrorCode.NotFound, result.ErrorCode);
    }
    
    [Fact]
    public void NextFromWaitlist_PrioritizesHigherActivity_ThenEarlierJoinedAt()
    {
        var baseTime = new DateTime(2026, 11, 8, 12, 0, 0, DateTimeKind.Utc);

        var members = new List<GroupMember>
        {
            new()
            {
                GroupMemberId = 1,
                UserId = "less-active-earlier",
                JoinedAt = baseTime.AddMinutes(-20),
                ParticipantStatus = ParticipantStatus.Waitlisted
            },
            new()
            {
                GroupMemberId = 2,
                UserId = "more-active-later",
                JoinedAt = baseTime.AddMinutes(-5),
                ParticipantStatus = ParticipantStatus.Waitlisted
            },
            new()
            {
                GroupMemberId = 3,
                UserId = "already-registered",
                JoinedAt = baseTime.AddMinutes(-30),
                ParticipantStatus = ParticipantStatus.Registered
            }
        };

        var activityCounts = new Dictionary<string, int>
        {
            ["less-active-earlier"] = 1,
            ["more-active-later"] = 4,
            ["already-registered"] = 10
        };

        var next = ParticipationRules.NextFromWaitlist(members, activityCounts);

        Assert.NotNull(next);
        Assert.Equal("more-active-later", next!.UserId);
    }

    [Fact]
    public void NextFromWaitlist_WhenActivityIsEqual_BreaksTieByEarlierJoinedAt()
    {
        var baseTime = new DateTime(2026, 11, 8, 12, 0, 0, DateTimeKind.Utc);

        var members = new List<GroupMember>
        {
            new()
            {
                GroupMemberId = 1,
                UserId = "later-user",
                JoinedAt = baseTime.AddMinutes(-5),
                ParticipantStatus = ParticipantStatus.Waitlisted
            },
            new()
            {
                GroupMemberId = 2,
                UserId = "earlier-user",
                JoinedAt = baseTime.AddMinutes(-15),
                ParticipantStatus = ParticipantStatus.Waitlisted
            }
        };

        var activityCounts = new Dictionary<string, int>
        {
            ["later-user"] = 3,
            ["earlier-user"] = 3
        };

        var next = ParticipationRules.NextFromWaitlist(members, activityCounts);

        Assert.NotNull(next);
        Assert.Equal("earlier-user", next!.UserId);
    }
}
