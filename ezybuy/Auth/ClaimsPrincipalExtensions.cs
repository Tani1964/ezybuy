using System.Security.Claims;

namespace ezybuy.Auth;

public static class ClaimsPrincipalExtensions
{
    // Customers can only reach their own data; admins can reach everyone's.
    public static bool CanAccess(this ClaimsPrincipal user, string customerId) =>
        user.IsInRole(Roles.Admin) || user.FindFirstValue(TokenService.CustomerIdClaim) == customerId;
}
