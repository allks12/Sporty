using Sporty.Data.Entities;

namespace Sporty.Services.Groups;

public class ParticipationRules
{
    public static bool MeetsMin(int registeredCountIncludingOrganizer, int? minMembers)
    => registeredCountIncludingOrganizer >= minMembers;
    
    public static ParticipantStatus DecideStatus(int registeredCount, int? maxMembers) =>
        !maxMembers.HasValue || registeredCount < maxMembers.Value
            ? ParticipantStatus.Registered
            : ParticipantStatus.Waitlisted;
public static int GetEvenGroupAdmissionCount(
    int registeredCount, int maxMembers, int waitingCount)
{
    int playersNeeded = registeredCount % 2 == 0 ? 2 : 1;
    int freePlaces = maxMembers - registeredCount;

    if (waitingCount >= playersNeeded && freePlaces >= playersNeeded)
    {
        return playersNeeded;
    }

    return 0;
}

public static GroupMember? NextFromWaitlist(
    IEnumerable<GroupMember> members,
    IReadOnlyDictionary<string, int>? activityCounts = null) =>
        members
            .Where(m => m.ParticipantStatus == ParticipantStatus.Waitlisted)
            .OrderByDescending(m => activityCounts is not null && activityCounts.TryGetValue(m.UserId, out var count) ? count : 0)
            .ThenBy(m => m.JoinedAt)
            .ThenBy(m => m.GroupMemberId)
            .FirstOrDefault();
}