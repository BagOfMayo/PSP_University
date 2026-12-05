namespace Pricing.Application.Models;

public class TenantRatesUpdate
{
    public decimal? VatRate { get; set; }
    public decimal? LoyaltyRate { get; set; }
    public decimal? MaxDiscountRate { get; set; }
    public decimal? FirstOrderRate { get; set; }
}
