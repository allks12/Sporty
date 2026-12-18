using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Sporty.Data.Contexts;
using Sporty.Data.Entities;
using Sporty.Services.Common;
using Sporty.Services.Notifications;

namespace Sporty.Services.Groups;

public interface IGroupService {
    Task<OperationResult<int>> CreateAsync(string organizerId, CreateGroupInput input);
    Task<OperationResult<ParticipantStatus>> JoinAsync(int groupId, string userId, CancellationToken cancellationToken = default);
    Task<OperationResult<ParticipantStatus?>> LeaveAsync(int groupId, string userId, CancellationToken cancellationToken = default);
    Task<List<Group>> ListByOrganizerAsync(string userId);
    Task<List<Group>> ListForUserAsync(string userId);
    Task<Group?> GetByIdAsync(int groupId);
    Task<List<Group>> ListAllAsync();
    Task<OperationResult<int>> DeleteAsync(int groupId, string userId, bool isAdmin, string? reason = null);
    Task<OperationResult<int>> CreateForTimeSlotAsync(
        string organizerId,
        int timeSlotId,
        int sportId,
        int? districtId,
        int minMembers,
        int maxMembers,
        bool requireEvenPlayerCount,
        CancellationToken cancellationToken = default);
}

public class GroupService : IGroupService {
    private readonly SportyDbContext db;
    private readonly TimeProvider timeProvider;
    private readonly INotificationService notificationService;

    public GroupService(SportyDbContext db, TimeProvider timeProvider, INotificationService notificationService) {
        this.db = db;
        this.timeProvider = timeProvider;
        this.notificationService = notificationService;
    }

    public async Task<OperationResult<int>> CreateAsync(string organizerId, CreateGroupInput input) {
        if (input.MaxMembers < input.MinMembers) {
            return OperationResult<int>.Failure(ErrorCode.Validation, "Максималният брой не може да е по-малък от минималния.");
        }
        if (input.TimeSlotId is null && input.EndTime is null)
        {
            return OperationResult<int>.Failure(
                ErrorCode.Validation,
                "Избери краен час.");
        }

        var now = GetCurrentBulgarianTime();
        var startAt = input.Date!.Value.ToDateTime(input.StartTime!.Value);
        if (startAt <= now) {
            return OperationResult<int>.Failure(ErrorCode.Validation, "Групата не може да започне в миналото.");
        }

        var group = BuildGroup(organizerId, input);

        db.Groups.Add(group);
        await db.SaveChangesAsync();
        return OperationResult<int>.Success(group.GroupId);
    }

    public async Task<OperationResult<ParticipantStatus>> JoinAsync(
        int groupId, 
        string userId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        
        await db.Database.ExecuteSqlRawAsync(
            """SELECT 1 FROM "Groups" WHERE "GroupId" = {0} FOR UPDATE;""",
            [groupId],
            cancellationToken);
        
        var group = await db.Groups
            .Include(g => g.Members)
            .FirstOrDefaultAsync(g => g.GroupId == groupId, cancellationToken);

        if (group is null)
        {
            return OperationResult<ParticipantStatus>.Failure(ErrorCode.NotFound, "Групата не съществува.");
        }

        var now = GetCurrentBulgarianTime();

        if (group.Status is GroupStatus.Cancelled or GroupStatus.Completed
            || group.StartAt <= now)
        {
            return OperationResult<ParticipantStatus>.Failure(ErrorCode.Conflict,
                "Включването в тази група не е възможно.");
        }

        if (group.Members.Any(m => m.UserId == userId))
        {
            return OperationResult<ParticipantStatus>.Failure(ErrorCode.Conflict, "Вече си записан в тази група.");
        }
        
        var registeredCount = group.Members.Count(m => m.ParticipantStatus == ParticipantStatus.Registered);
        var participantStatus = ParticipationRules.DecideStatus(registeredCount, group.MaxMembers);
        var admittedUserIds = new List<string>();

        if (group.RequireEvenPlayerCount)
        {
            participantStatus = ParticipantStatus.Waitlisted;

            
            var waitingCount = group.Members.Count(
                m => m.ParticipantStatus == ParticipantStatus.Waitlisted) + 1;

            var admissionCount = ParticipationRules.GetEvenGroupAdmissionCount(
                registeredCount, group.MaxMembers, waitingCount);

            for (var i = 0; i < admissionCount; i++)
            {
                var next = ParticipationRules.NextFromWaitlist(group.Members);
                if (next is null)
                {
                    participantStatus = ParticipantStatus.Registered;
                    admittedUserIds.Add(userId);
                    break;
                }

                next.ParticipantStatus = ParticipantStatus.Registered;
                admittedUserIds.Add(next.UserId);
            }
        }

        group.Members.Add(new GroupMember
        {
            UserId = userId,
            JoinedAt = DateTime.SpecifyKind(timeProvider.GetUtcNow().UtcDateTime, DateTimeKind.Utc),
            ParticipantStatus = participantStatus
        });

        var registeredAfterJoin = group.Members.Count(
            m => m.ParticipantStatus == ParticipantStatus.Registered);

        if (registeredAfterJoin > registeredCount && registeredAfterJoin >= group.MaxMembers)
        {
            GroupStateMachine.TryTransition(group, GroupStatus.Full);
        }

        await db.SaveChangesAsync(cancellationToken);

        if (admittedUserIds.Count > 0)
        {
            await notificationService.CreateForUsersAsync(
                admittedUserIds,
                "Участието ти е потвърдено",
                $"Вече си сред участниците в група #{group.GroupId}.");
        }

        if (participantStatus == ParticipantStatus.Registered && !string.IsNullOrWhiteSpace(group.OrganizerId))
        {
            await notificationService.CreateForUsersAsync([group.OrganizerId], "Нов участник", $"Към група #{group.GroupId} се присъедини нов участник.");
        }

        await transaction.CommitAsync(cancellationToken);
        
        return OperationResult<ParticipantStatus>.Success(participantStatus);
    }
    
    public async Task<OperationResult<ParticipantStatus?>> LeaveAsync(
        int groupId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        await db.Database.ExecuteSqlRawAsync(
            """SELECT 1 FROM "Groups" WHERE "GroupId" = {0} FOR UPDATE;""",
            [groupId],
            cancellationToken);

        var group = await db.Groups
            .Include(g => g.Members)
            .FirstOrDefaultAsync(g => g.GroupId == groupId, cancellationToken);

        if (group is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return OperationResult<ParticipantStatus?>.Failure(ErrorCode.NotFound, "Групата не съществува.");
        }

        if (group.OrganizerId == userId)
        {
            await transaction.RollbackAsync(cancellationToken);
            return OperationResult<ParticipantStatus?>.Failure(ErrorCode.Forbidden, "Организаторът не може да напусне групата.");
        }

        var now = GetCurrentBulgarianTime();

        if (group.Status is GroupStatus.Cancelled or GroupStatus.Completed || group.StartAt <= now)
        {
            await transaction.RollbackAsync(cancellationToken);
            return OperationResult<ParticipantStatus?>.Failure(ErrorCode.Conflict, "Напускането на тази група не е възможно.");
        }

        var member = group.Members.FirstOrDefault(m => m.UserId == userId);
        if (member is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return OperationResult<ParticipantStatus?>.Failure(ErrorCode.NotFound, "Не си записан в тази група.");
        }

        var wasRegistered = member.ParticipantStatus == ParticipantStatus.Registered;

        group.Members.Remove(member);
        db.GroupMembers.Remove(member);

        ParticipantStatus? promotedStatus = null;
        var promotedUserIds = new List<string>();

        if (wasRegistered)
        {
            var waitlistedUserIds = group.Members
                .Where(m => m.ParticipantStatus == ParticipantStatus.Waitlisted)
                .Select(m => m.UserId)
                .Distinct()
                .ToList();

            var activityCounts = waitlistedUserIds.Count == 0
                ? new Dictionary<string, int>()
                : await db.GroupMembers
                    .AsNoTracking()
                    .Where(m => waitlistedUserIds.Contains(m.UserId)
                                && m.GroupId != groupId
                                && m.ParticipantStatus == ParticipantStatus.Registered)
                    .GroupBy(m => m.UserId)
                    .Select(g => new { UserId = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.UserId, x => x.Count, cancellationToken);

            var registeredCount = group.Members.Count(m => m.ParticipantStatus == ParticipantStatus.Registered);
            var waitingCount = group.Members.Count(m => m.ParticipantStatus == ParticipantStatus.Waitlisted);

            var admissionCount = group.RequireEvenPlayerCount
                ? ParticipationRules.GetEvenGroupAdmissionCount(
                    registeredCount, group.MaxMembers, waitingCount)
                : Math.Min(1, waitingCount);

            for (var i = 0; i < admissionCount; i++)
            {
                var next = ParticipationRules.NextFromWaitlist(group.Members, activityCounts);
                if (next is null) break;

                next.ParticipantStatus = ParticipantStatus.Registered;
                promotedUserIds.Add(next.UserId);
                promotedStatus = ParticipantStatus.Registered;
            }

            var registeredAfterLeave = registeredCount + promotedUserIds.Count;

            if (group.Status == GroupStatus.Full && registeredAfterLeave < group.MaxMembers)
            {
                GroupStateMachine.TryTransition(group, GroupStatus.Open);
            }
            else if (group.Status == GroupStatus.Open && registeredAfterLeave == group.MaxMembers)
            {
                GroupStateMachine.TryTransition(group, GroupStatus.Full);
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        if (wasRegistered && !string.IsNullOrWhiteSpace(group.OrganizerId))
        {
            var registeredCount = group.Members.Count(
                m => m.ParticipantStatus == ParticipantStatus.Registered);

            var message = $"Участник напусна група #{group.GroupId}.";

            if (group.RequireEvenPlayerCount
             && registeredCount % 2 == 1
             && !group.Members.Any(m => m.ParticipantStatus == ParticipantStatus.Waitlisted))
            {
                message += $" Брой записани: {registeredCount}. Няма чакащи. За два равни отбора е нужен още един играч.";
            }

            await notificationService.CreateForUsersAsync(
                [group.OrganizerId], "Участник напусна", message);
        }

        if (promotedUserIds.Count > 0)
        {
            await notificationService.CreateForUsersAsync(
                promotedUserIds,
                "Освободи се място",
                $"Ти си преместен от списъка с чакащи в група #{group.GroupId}.");
        }

        await transaction.CommitAsync(cancellationToken);

        return OperationResult<ParticipantStatus?>.Success(promotedStatus);
    }
    
    private DateTime GetCurrentBulgarianTime()
    {
        var sofiaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Sofia");
        return TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), sofiaTimeZone).DateTime;
    }

    public Task<List<Group>> ListByOrganizerAsync(string userId) =>
        Query().Where(g => g.OrganizerId == userId).ToListAsync();

    public Task<List<Group>> ListForUserAsync(string userId) =>
        Query().Where(g => g.OrganizerId == userId || g.Members.Any(m => m.UserId == userId)).ToListAsync();

    public Task<Group?> GetByIdAsync(int groupId) =>
        Query().FirstOrDefaultAsync(g => g.GroupId == groupId);

    public Task<List<Group>> ListAllAsync() =>
        Query().ToListAsync();

    //The organizer can delete their own group; an admin can delete any group
    public async Task<OperationResult<int>> DeleteAsync(int groupId, string userId, bool isAdmin, string? reason = null) {
        var group = await db.Groups
            .Include(g => g.Members)
            .FirstOrDefaultAsync(g => g.GroupId == groupId);

        if (group is null) {
            return OperationResult<int>.Failure(ErrorCode.NotFound, "Групата не съществува.");
        }

        if (!isAdmin && group.OrganizerId != userId) {
            return OperationResult<int>.Failure(ErrorCode.Forbidden, "Можеш да изтриеш само своя група.");
        }

        var userIds = group.Members
            .Select(m => m.UserId)
            .Append(group.OrganizerId ?? string.Empty)
            .Where(id => !string.IsNullOrWhiteSpace(id) && id != userId)
            .Distinct()
            .ToList();

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync() : null;

        db.GroupMembers.RemoveRange(group.Members);
        db.Groups.Remove(group);
        await db.SaveChangesAsync();

        if(userIds.Count > 0)
        {
            var message = isAdmin && !string.IsNullOrWhiteSpace(reason)
                ? $"Група #{group.GroupId} беше изтрита от администратор. Причина: {reason.Trim()}"
                : $"Група #{group.GroupId} беше изтрита от организатора.";

            await notificationService.CreateForUsersAsync(userIds, 
                "Групата е изтрита",
                message);
        }
        if(transaction is not null)
        {
            await transaction.CommitAsync();
        }
        return OperationResult<int>.Success(groupId);
    }

    public async Task<OperationResult<int>> CreateForTimeSlotAsync(
        string organizerId, 
        int timeSlotId, 
        int sportId, 
        int? districtId, 
        int minMembers,
        int maxMembers,
        bool requireEvenPlayerCount,
        CancellationToken cancellationToken = default)
    {
        if (maxMembers < minMembers)
        {
            return OperationResult<int>.Failure(
                ErrorCode.Validation,
                "Максималният брой не може да е по-малък от минималния.");
        }
        
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        
        await db.Database.ExecuteSqlRawAsync(
            """SELECT 1 FROM "TimeSlots" WHERE "TimeSlotId" = {0} FOR UPDATE;""",
            [timeSlotId],
            cancellationToken);
        
        var slot = await db.TimeSlots
            .Include(t => t.Group)
            .FirstOrDefaultAsync(t => t.TimeSlotId == timeSlotId, cancellationToken);

        if (slot is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return OperationResult<int>.Failure(ErrorCode.Conflict,
                "Избраният час не съществува.");
        }

        if (slot.IsReserved || slot.Group is not null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return OperationResult<int>.Failure(ErrorCode.Conflict,
                "Избраният час вече е резервиран.");
        }
        
        var nowSofia = GetCurrentBulgarianTime();
        var maxAllowedStart = nowSofia.AddDays(7);
        
        var slotStart = DateTime.SpecifyKind(slot.StartAt, DateTimeKind.Unspecified);
        var nowUnspecified = DateTime.SpecifyKind(nowSofia, DateTimeKind.Unspecified);
        var maxAllowedUnspecified = DateTime.SpecifyKind(maxAllowedStart, DateTimeKind.Unspecified);

        if (slotStart <= nowUnspecified)
        {
            await transaction.RollbackAsync(cancellationToken);
            return OperationResult<int>.Failure(ErrorCode.Conflict,
                "Не може да се резервира минал или текущ час.");
        }

        if (slotStart > maxAllowedUnspecified)
        {
            await transaction.RollbackAsync(cancellationToken);
            return OperationResult<int>.Failure(ErrorCode.Validation,
                "Група с регистрирано игрище може да се създаде най-много до 7 дни напред.");
        }

        slot.IsReserved = true;

        var input = new CreateGroupInput
        {
            SportId = sportId,
            DistrictId = districtId,
            CustomLocation = string.Empty,
            Date = DateOnly.FromDateTime(slotStart),
            StartTime = TimeOnly.FromDateTime(slotStart),
            MinMembers = minMembers,
            MaxMembers = maxMembers,
            RequireEvenPlayerCount = requireEvenPlayerCount,
            TimeSlotId = slot.TimeSlotId
        };

        var created = await CreateAsync(organizerId, input);
        if (!created.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return created;
        }
        
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return created;
    }
    
    private Group BuildGroup(string organizerId, CreateGroupInput input)
    {
        var group = new Group
        {
            OrganizerId = organizerId,
            SportId = input.SportId!.Value,
            DistrictId = input.DistrictId,
            CustomLocation = input.CustomLocation?.Trim(),
            StartAt = input.Date!.Value.ToDateTime(input.StartTime!.Value),
            EndAt = input.EndTime is TimeOnly endTime
    ? input.Date!.Value.ToDateTime(endTime)
    : null,
            MinMembers = input.MinMembers,
            MaxMembers = input.MaxMembers!.Value,
            RequireEvenPlayerCount = input.RequireEvenPlayerCount,
            TimeSlotId = input.TimeSlotId,
            Status = GroupStatus.Open
        };

        // The organizer is the first member of the group
        group.Members.Add(new GroupMember
        {
            UserId = organizerId,
            JoinedAt = DateTime.SpecifyKind(timeProvider.GetUtcNow().UtcDateTime, DateTimeKind.Utc),
            ParticipantStatus = ParticipantStatus.Registered
        });

        return group;
    }

    private IQueryable<Group> Query() =>
        db.Groups
            .AsNoTracking()
            .Include(g => g.Sport)
            .Include(g => g.District)
            .Include(g => g.Organizer)
            .Include(g => g.Members)
                .ThenInclude(m => m.User)
                    .ThenInclude(u => u.Contacts)
            .Include(g => g.Venue)
            .Include(g => g.TimeSlot)
                .ThenInclude(t => t!.Venue)
            .OrderByDescending(g => g.StartAt);
}
