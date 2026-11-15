using Pricing.Api.Errors;
using Pricing.Application;

namespace Pricing.Api;

public static class TenantHeader
{
    public const string Name = "X-Tenant-Id";

    public static TenantContext ToContext(string? headerValue)
    {
        if (string.IsNullOrWhiteSpace(headerValue))
        {
            throw new MissingTenantException("Trūksta antraštės " + Name + ".");
        }

        return new TenantContext(headerValue.Trim());
    }
}
