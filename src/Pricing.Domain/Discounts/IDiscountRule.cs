using Pricing.Domain.Models;

namespace Pricing.Domain.Discounts;

public interface IDiscountRule
{
    string Code { get; }
    
    int Priority { get; }
    
    string Group { get; }
    
    AppliedDiscount? Evaluate(DiscountContext context);
}
