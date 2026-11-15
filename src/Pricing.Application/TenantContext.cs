namespace Pricing.Application;

public class TenantContext
{
    public string TenantId { get; }

    public TenantContext(string tenantId)
    {
        if (string.IsNullOrWhiteSpace(tenantId))
        {
            throw new ArgumentException("Nuomininkas privalomas.", nameof(tenantId));
        }

        TenantId = tenantId;
    }
}
