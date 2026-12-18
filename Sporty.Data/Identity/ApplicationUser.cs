using Microsoft.AspNetCore.Identity;
using Sporty.Data.Entities;

namespace Sporty.Data.Identity;

public class ApplicationUser : IdentityUser {
    public string Name {get; set;} = string.Empty;
    public bool IsDeleted {get; set;}
    public DateTime CreatedAtUtc {get; set;}
    public ICollection<UserContact> Contacts {get; set;} = new List<UserContact>();
}
