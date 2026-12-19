using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Sporty.Data.Contexts;
using Sporty.Data.Entities;
using Sporty.Data.Identity;
using Sporty.Services.Common;
using Sporty.Services.Groups;
using Sporty.Services.Notifications;

namespace Sporty.UnitTests.Services;

public class GroupInvitationServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 15, 0, 0, TimeSpan.Zero);

    private static SportyDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<SportyDbContext>()
            .UseInMemoryDatabase($"group-invitation-tests-{Guid.NewGuid()}")
            .Options;

        var db = new SportyDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    private static GroupInvitationService CreateService(
        SportyDbContext db,
        FakeGroupService? fakeGroupService = null)
    {
        var clock = new FakeTimeProvider(Now);
        var notifications = new NotificationService(db, clock);
        return new GroupInvitationService(
            db,
            fakeGroupService ?? new FakeGroupService(),
            notifications,
            clock);
    }

    private static async Task<(ApplicationUser organizer, ApplicationUser invitee, Group group)> SeedGroupAndUsersAsync(SportyDbContext db)
    {
        var organizer = new ApplicationUser
        {
            Id = "org-1",
            UserName = "org@example.com",
            NormalizedUserName = "ORG@EXAMPLE.COM",
            Email = "org@example.com",
            NormalizedEmail = "ORG@EXAMPLE.COM"
        };

        var invitee = new ApplicationUser
        {
            Id = "user-2",
            UserName = "mina@example.com",
            NormalizedUserName = "MINA@EXAMPLE.COM",
            Email = "mina@example.com",
            NormalizedEmail = "MINA@EXAMPLE.COM"
        };

        db.Users.AddRange(organizer, invitee);

        var group = new Group
        {
            OrganizerId = organizer.Id,
            SportId = 1,
            CustomLocation = "Южен парк",
            DistrictId = 9,
            StartAt = Now.DateTime.AddDays(2),
            MinMembers = 4,
            MaxMembers = 10,
            Status = GroupStatus.Open
        };

        group.Members.Add(new GroupMember
        {
            UserId = organizer.Id,
            JoinedAt = Now.UtcDateTime,
            ParticipantStatus = ParticipantStatus.Registered
        });

        db.Groups.Add(group);
        await db.SaveChangesAsync();

        return (organizer, invitee, group);
    }

    [Fact]
    public async Task InviteByEmail_CreatesPendingInvitation_AndSendsNotification()
    {
        using var db = CreateDb();
        var (organizer, invitee, group) = await SeedGroupAndUsersAsync(db);
        var service = CreateService(db);

        var result = await service.InviteByEmailAsync(group.GroupId, organizer.Id, "mina@example.com");

        Assert.True(result.Succeeded);

        var invitation = await db.GroupInvitations.SingleAsync();
        Assert.Equal(group.GroupId, invitation.GroupId);
        Assert.Equal(organizer.Id, invitation.InvitedByUserId);
        Assert.Equal(invitee.Id, invitation.InvitedUserId);
        Assert.Equal(InvitationStatus.Pending, invitation.Status);

        var notification = await db.Notifications.SingleAsync();
        Assert.Equal(invitee.Id, notification.UserId);
        Assert.Equal("Покана за група", notification.Title);
    }

    [Fact]
    public async Task InviteByEmail_DuplicatePendingInvitation_IsRejected()
    {
        using var db = CreateDb();
        var (organizer, _, group) = await SeedGroupAndUsersAsync(db);
        var service = CreateService(db);

        var first = await service.InviteByEmailAsync(group.GroupId, organizer.Id, "mina@example.com");
        var second = await service.InviteByEmailAsync(group.GroupId, organizer.Id, "mina@example.com");

        Assert.True(first.Succeeded);
        Assert.False(second.Succeeded);
        Assert.Equal(ErrorCode.Conflict, second.ErrorCode);
    }

    [Fact]
    public async Task InviteByEmail_UnknownUser_ReturnsNotFound()
    {
        using var db = CreateDb();
        var (organizer, _, group) = await SeedGroupAndUsersAsync(db);
        var service = CreateService(db);

        var result = await service.InviteByEmailAsync(group.GroupId, organizer.Id, "missing@example.com");

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorCode.NotFound, result.ErrorCode);
    }

    [Fact]
    public async Task Respond_Accept_MarksAccepted_AndCallsGroupJoin()
    {
        using var db = CreateDb();
        var (organizer, invitee, group) = await SeedGroupAndUsersAsync(db);
        var fakeGroupService = new FakeGroupService { NextJoinResult = OperationResult<ParticipantStatus>.Success(ParticipantStatus.Registered) };
        var service = CreateService(db, fakeGroupService);

        var inviteResult = await service.InviteByEmailAsync(group.GroupId, organizer.Id, "mina@example.com");
        var respondResult = await service.RespondAsync(inviteResult.Value, invitee.Id, accept: true);

        Assert.True(respondResult.Succeeded);
        Assert.Equal(ParticipantStatus.Registered, respondResult.Value);
        Assert.Equal((group.GroupId, invitee.Id), fakeGroupService.LastJoinCall);

        var updated = await db.GroupInvitations.SingleAsync();
        Assert.Equal(InvitationStatus.Accepted, updated.Status);
        Assert.NotNull(updated.RespondedAtUtc);
    }

    [Fact]
    public async Task Respond_Decline_MarksDeclined_WithoutJoiningGroup()
    {
        using var db = CreateDb();
        var (organizer, invitee, group) = await SeedGroupAndUsersAsync(db);
        var fakeGroupService = new FakeGroupService();
        var service = CreateService(db, fakeGroupService);

        var inviteResult = await service.InviteByEmailAsync(group.GroupId, organizer.Id, "mina@example.com");
        var respondResult = await service.RespondAsync(inviteResult.Value, invitee.Id, accept: false);

        Assert.True(respondResult.Succeeded);
        Assert.Null(respondResult.Value);
        Assert.Null(fakeGroupService.LastJoinCall);

        var updated = await db.GroupInvitations.SingleAsync();
        Assert.Equal(InvitationStatus.Declined, updated.Status);
        Assert.NotNull(updated.RespondedAtUtc);
    }

    private sealed class FakeGroupService : IGroupService
    {
        public OperationResult<ParticipantStatus> NextJoinResult { get; set; } =
            OperationResult<ParticipantStatus>.Success(ParticipantStatus.Registered);

        public (int groupId, string userId)? LastJoinCall { get; private set; }

        public Task<OperationResult<ParticipantStatus>> JoinAsync(int groupId, string userId, CancellationToken cancellationToken = default)
        {
            LastJoinCall = (groupId, userId);
            return Task.FromResult(NextJoinResult);
        }

        public Task<OperationResult<int>> CreateAsync(string organizerId, CreateGroupInput input) => throw new NotImplementedException();
        public Task<OperationResult<ParticipantStatus?>> LeaveAsync(int groupId, string userId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<List<Group>> ListByOrganizerAsync(string userId) => throw new NotImplementedException();
        public Task<List<Group>> ListForUserAsync(string userId) => throw new NotImplementedException();
        public Task<Group?> GetByIdAsync(int groupId) => throw new NotImplementedException();
        public Task<List<Group>> ListAllAsync() => throw new NotImplementedException();
        public Task<OperationResult<int>> DeleteAsync(int groupId, string userId, bool isAdmin, string? reason = null) => throw new NotImplementedException();
        public Task<OperationResult<int>> CreateForTimeSlotAsync(string organizerId, int timeSlotId, int sportId, int? districtId, int minMembers, int maxMembers, bool requireEvenPlayerCount, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
