namespace Pricing.Domain.Models;

public class PricingResult
{
    public List<LineResult> Lines { get; set; } = new List<LineResult>();

    public decimal TotalBilledHours { get; set; }
    
    public decimal Subtotal { get; set; }

    public List<AppliedDiscount> Discounts { get; set; } = new List<AppliedDiscount>();
    
    public List<SkippedDiscount> NotApplied { get; set; } = new List<SkippedDiscount>();
    
    public decimal Net { get; set; }

    public decimal Vat { get; set; }

    public decimal Total { get; set; }
}
