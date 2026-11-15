namespace Pricing.Domain.Models;

public class AppliedDiscount
{
    public string Rule { get; set; } = "";
    
    public decimal RequestedAmount { get; set; }
    
    public decimal Amount { get; set; }

    public string Note { get; set; } = "";
}
