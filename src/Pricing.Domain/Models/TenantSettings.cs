namespace Pricing.Domain.Models;

public class TenantSettings
{
    public string TenantId { get; set; } = "";
    
    public decimal VatRate { get; set; }

    public List<VolumeTier> VolumeTiers { get; set; } = new List<VolumeTier>();
    
    public decimal LoyaltyRate { get; set; }
    
    public decimal MaxDiscountRate { get; set; }

    public decimal FirstOrderRate { get; set; }
}
