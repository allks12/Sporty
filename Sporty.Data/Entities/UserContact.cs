using Sporty.Data.Identity;

namespace Sporty.Data.Entities;

public class UserContact
{
    public int UserContactId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public string ContactType { get; set; } = string.Empty;
    public string ContactValue { get; set; } = string.Empty;
}