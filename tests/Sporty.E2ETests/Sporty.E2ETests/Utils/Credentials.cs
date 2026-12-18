using Sporty.Services.Identity;

namespace Sporty.E2ETests.Utils;

//The users that IdentitySeeder creates on every start of Sporty
public static class Credentials
{
    public const string DemoUserEmail = IdentitySeeder.DemoUserEmail;
    public const string DemoUserPassword = IdentitySeeder.DemoUserPassword;
    public const string AdminEmail = IdentitySeeder.AdminEmail;
    public const string AdminPassword = IdentitySeeder.AdminPassword;
}
