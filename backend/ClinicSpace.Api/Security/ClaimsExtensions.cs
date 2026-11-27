using System.Security.Claims;
using ClinicSpace.Api.Domain;

namespace ClinicSpace.Api.Security;

public static class Policies
{
    public const string Admin = nameof(UserRole.Admin);
    public const string Requester = nameof(UserRole.Requester);
}

public static class ClaimsExtensions
{
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? throw new InvalidOperationException("Signed-in user has no id claim."));

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole(nameof(UserRole.Admin));

    public static ClaimsPrincipal ToPrincipal(this User user, string authenticationScheme)
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        }, authenticationScheme);
        return new ClaimsPrincipal(identity);
    }
}
