using System.Security.Claims;
using Pricing.Api.Errors;
using Pricing.Application;

namespace Pricing.Api.Auth;

public static class CurrentUser
{
    public const string NameClaim = "name";
    public const string TenantClaim = "tenant_id";
    public const string RoleClaim = "role";

    public static TenantContext Tenant(ClaimsPrincipal user)
    {
        Claim? tenantClaim = user.FindFirst(TenantClaim);
        if (tenantClaim == null || string.IsNullOrWhiteSpace(tenantClaim.Value))
        {
            throw new MissingTenantException("Prisijungęs naudotojas nepriskirtas nuomininkui.");
        }

        return new TenantContext(tenantClaim.Value);
    }
}
