using Pricing.Domain.Models;

namespace Pricing.Domain.Discounts;

public class LoyaltyDiscountRule : IDiscountRule
{
    public string Code { get; } = "LOYALTY";
    
    public int Priority { get; } = 21;  

    public string Group { get; } = DiscountGroups.Personal;

    public AppliedDiscount? Evaluate(DiscountContext context)
    {
        decimal rate = context.Input.Settings.LoyaltyRate;
        if (!context.Input.Client.IsLoyal || rate <= 0)
        {
            return null;
        }

        decimal amount = Money.Round2(context.AmountAfterPreviousDiscounts * rate);
        decimal percent = rate * 100;

        AppliedDiscount discount = new AppliedDiscount();
        discount.Rule = Code;
        discount.RequestedAmount = amount;
        discount.Amount = amount;
        discount.Note = "Lojalumo nuolaida " + percent.ToString("0.##") + " %";
        return discount;
    }
}
