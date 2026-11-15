using Pricing.Domain.Models;

namespace Pricing.Domain.Discounts;

public class DiscountContext
{
    public PricingInput Input { get; }

    public decimal Subtotal { get; }

    public decimal TotalBilledHours { get; }
    
    public decimal AmountAfterPreviousDiscounts { get; }

    public DiscountContext(PricingInput input, decimal subtotal, decimal totalBilledHours, decimal amountAfterPreviousDiscounts)
    {
        Input = input;
        Subtotal = subtotal;
        TotalBilledHours = totalBilledHours;
        AmountAfterPreviousDiscounts = amountAfterPreviousDiscounts;
    }
}
