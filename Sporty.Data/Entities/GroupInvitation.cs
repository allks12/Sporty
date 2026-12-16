using Sporty.Data.Identity;

namespace Sporty.Data.Entities;

public class GroupInvitation
{
    public int GroupInvitationId { get; set; }

    public int GroupId { get; set; }
    public Group Group { get; set; } = null!;

    public string InvitedByUserId { get; set; } = string.Empty;
    public ApplicationUser InvitedByUser { get; set; } = null!;

    public string InvitedUserId { get; set; } = string.Empty;
    public ApplicationUser InvitedUser { get; set; } = null!;

    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? RespondedAtUtc { get; set; }
}

public enum InvitationStatus
{
    Pending,
    Accepted,
    Declined
}