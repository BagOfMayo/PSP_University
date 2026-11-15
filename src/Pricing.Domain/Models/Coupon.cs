namespace Pricing.Domain.Models;

public class Coupon
{
    public string Code { get; set; } = "";
    
    public decimal Rate { get; set; }
    
    public DateOnly ValidUntil { get; set; }
}
