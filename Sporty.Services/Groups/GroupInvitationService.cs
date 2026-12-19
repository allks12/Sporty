using Microsoft.EntityFrameworkCore;
using Sporty.Data.Contexts;
using Sporty.Data.Entities;
using Sporty.Services.Common;
using Sporty.Services.Notifications;

namespace Sporty.Services.Groups;

public interface IGroupInvitationService
{
    Task<OperationResult<int>> InviteByEmailAsync(
        int groupId,
        string invitedByUserId,
        string invitedEmail,
        CancellationToken cancellationToken = default);

    Task<List<GroupInvitation>> ListPendingForUserAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<OperationResult<ParticipantStatus?>> RespondAsync(
        int invitationId,
        string userId,
        bool accept,
        CancellationToken cancellationToken = default);
}

public class GroupInvitationService : IGroupInvitationService
{
    private readonly SportyDbContext _db;
    private readonly IGroupService _groupService;
    private readonly INotificationService _notificationService;
    private readonly TimeProvider _timeProvider;

    public GroupInvitationService(
        SportyDbContext db,
        IGroupService groupService,
        INotificationService notificationService,
        TimeProvider timeProvider)
    {
        _db = db;
        _groupService = groupService;
        _notificationService = notificationService;
        _timeProvider = timeProvider;
    }

    public async Task<OperationResult<int>> InviteByEmailAsync(
        int groupId,
        string invitedByUserId,
        string invitedEmail,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = invitedEmail.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(normalizedEmail))
        {
            return OperationResult<int>.Failure(ErrorCode.Validation, "Въведи валиден имейл.");
        }

        var group = await _db.Groups
            .Include(g => g.Members)
            .Include(g => g.Sport)
            .FirstOrDefaultAsync(g => g.GroupId == groupId, cancellationToken);

        if (group is null)
        {
            return OperationResult<int>.Failure(ErrorCode.NotFound, "Групата не съществува.");
        }

        if (group.Status is GroupStatus.Cancelled or GroupStatus.Completed)
        {
            return OperationResult<int>.Failure(ErrorCode.Conflict, "Не може да се канят участници в приключила или отменена група.");
        }

        var invitedUser = await _db.Users
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

        if (invitedUser is null)
        {
            return OperationResult<int>.Failure(ErrorCode.NotFound, "Няма регистриран потребител с този имейл.");
        }

        if (invitedUser.Id == invitedByUserId)
        {
            return OperationResult<int>.Failure(ErrorCode.Validation, "Не можеш да поканиш себе си.");
        }

        if (group.Members.Any(m => m.UserId == invitedUser.Id))
        {
            return OperationResult<int>.Failure(ErrorCode.Conflict, "Потребителят вече е в групата.");
        }

        var hasPending = await _db.GroupInvitations
            .AnyAsync(i => i.GroupId == groupId
                        && i.InvitedUserId == invitedUser.Id
                        && i.Status == InvitationStatus.Pending, cancellationToken);

        if (hasPending)
        {
            return OperationResult<int>.Failure(ErrorCode.Conflict, "Вече има изпратена активна покана до този потребител.");
        }

        var invitation = new GroupInvitation
        {
            GroupId = groupId,
            InvitedByUserId = invitedByUserId,
            InvitedUserId = invitedUser.Id,
            Status = InvitationStatus.Pending,
            CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
        };

        _db.GroupInvitations.Add(invitation);
        await _db.SaveChangesAsync(cancellationToken);

        await _notificationService.CreateForUsersAsync(
            [invitedUser.Id],
            "Покана за група",
            $"Имаш покана за група #{group.GroupId} ({group.Sport.SportName} на {group.StartAt:dd.MM.yyyy HH:mm}). Отвори известията, за да я приемеш или откажеш.");

        return OperationResult<int>.Success(invitation.GroupInvitationId);
    }

    public Task<List<GroupInvitation>> ListPendingForUserAsync(
        string userId,
        CancellationToken cancellationToken = default) =>
        _db.GroupInvitations
            .AsNoTracking()
            .Include(i => i.Group)
                .ThenInclude(g => g.Sport)
            .Include(i => i.InvitedByUser)
            .Where(i => i.InvitedUserId == userId && i.Status == InvitationStatus.Pending)
            .OrderByDescending(i => i.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<OperationResult<ParticipantStatus?>> RespondAsync(
        int invitationId,
        string userId,
        bool accept,
        CancellationToken cancellationToken = default)
    {
        var invitation = await _db.GroupInvitations
            .FirstOrDefaultAsync(i => i.GroupInvitationId == invitationId && i.InvitedUserId == userId, cancellationToken);

        if (invitation is null)
        {
            return OperationResult<ParticipantStatus?>.Failure(ErrorCode.NotFound, "Поканата не е намерена.");
        }

        if (invitation.Status != InvitationStatus.Pending)
        {
            return OperationResult<ParticipantStatus?>.Failure(ErrorCode.Conflict, "Вече си отговорил на тази покана.");
        }

        invitation.Status = accept ? InvitationStatus.Accepted : InvitationStatus.Declined;
        invitation.RespondedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        await _db.SaveChangesAsync(cancellationToken);

        if (!accept)
        {
            return OperationResult<ParticipantStatus?>.Success(null);
        }

        var joinResult = await _groupService.JoinAsync(invitation.GroupId, userId, cancellationToken);
        if (!joinResult.Succeeded)
        {
            return OperationResult<ParticipantStatus?>.Failure(
                joinResult.ErrorCode,
                joinResult.Errors.ToArray());
        }

        return OperationResult<ParticipantStatus?>.Success(joinResult.Value);
    }
}
