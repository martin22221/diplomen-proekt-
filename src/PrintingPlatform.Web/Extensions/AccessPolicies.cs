using System.Security.Claims;
using PrintingPlatform.Web.Common;

namespace PrintingPlatform.Web.Extensions;

public static class AccessPolicies
{
    public const string Customer = "CustomerAccess";
    public const string ModelFile = "ModelFileAccess";

    public static bool IsCustomer(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true && user.HasClaim(claim => claim.Type == ClaimTypes.NameIdentifier) &&
        (user.IsInRole(RoleNames.Customer) || !user.HasClaim(claim => claim.Type == ClaimTypes.Role));
}
