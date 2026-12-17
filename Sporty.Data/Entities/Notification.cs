using Sporty.Data.Identity;

namespace Sporty.Data.Entities;

public class Notification {
    public int NotificationId {get; set;}
    public string UserId {get; set;} = string.Empty;
    public ApplicationUser User {get; set;} = null!;
    public string Title {get; set;} = string.Empty;
    public string Message {get; set;} = string.Empty;
    public DateTime CreatedAtUtc {get; set;}
    public bool IsRead {get; set;}
}