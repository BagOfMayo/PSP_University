namespace Pricing.Domain.Models;

public class PricingInput
{
    public TenantSettings Settings { get; set; } = new TenantSettings();

    public List<PricingLine> Lines { get; set; } = new List<PricingLine>();

    public Client Client { get; set; } = new Client();
    
    public DateOnly InvoiceDate { get; set; }
    
    public Coupon? Coupon { get; set; }

    public bool IsFirstOrder { get; set; }
}
