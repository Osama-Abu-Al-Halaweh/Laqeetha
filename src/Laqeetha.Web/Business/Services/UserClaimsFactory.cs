using System.Security.Claims;
using Laqeetha.Web.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Claim = System.Security.Claims.Claim;

namespace Laqeetha.Web.Business.Services;

// Adds the name and the Student ID or Employee Number to the login cookie, for the user menu in _Layout.
// The menu reads the cookie and not the database, because the Error page has the same layout
// and must also work when the database is down.
// Identity calls this class at login. It is a hook of ASP.NET Core Identity, not a new pattern in our design.
public class UserClaimsFactory : UserClaimsPrincipalFactory<User, AppRole>
{
    public const string FirstName = ClaimTypes.GivenName;
    public const string LastName = ClaimTypes.Surname;
    public const string StudentId = "StudentId";
    public const string EmployeeNumber = "EmployeeNumber";

    public UserClaimsFactory(
        UserManager<User> userManager,
        RoleManager<AppRole> roleManager,
        IOptions<IdentityOptions> options)
        : base(userManager, roleManager, options)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(User user)
    {
        // The base class adds the id, the email and the role.
        var identity = await base.GenerateClaimsAsync(user);

        identity.AddClaim(new Claim(FirstName, user.FirstName));
        identity.AddClaim(new Claim(LastName, user.LastName));

        // A user has exactly one of the two.
        if (user.StudentId != null)
        {
            identity.AddClaim(new Claim(StudentId, user.StudentId));
        }

        if (user.EmployeeNumber != null)
        {
            identity.AddClaim(new Claim(EmployeeNumber, user.EmployeeNumber));
        }

        return identity;
    }
}
