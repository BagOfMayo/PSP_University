using Pricing.Domain.Models;

namespace Pricing.Domain.Discounts;

public class FirstOrderDiscountRule : IDiscountRule
{
    public string Code { get; } = "FIRST_ORDER";

    public int Priority { get; } = 22;

    public string Group { get; } = DiscountGroups.Personal;

    public AppliedDiscount? Evaluate(DiscountContext context)
    {
        decimal rate = context.Input.Settings.FirstOrderRate;
        if (!context.Input.IsFirstOrder || rate <= 0)
        {
            return null;
        }

        decimal amount = Money.Round2(context.AmountAfterPreviousDiscounts * rate);
        decimal percent = rate * 100;

        AppliedDiscount discount = new AppliedDiscount();
        discount.Rule = Code;
        discount.RequestedAmount = amount;
        discount.Amount = amount;
        discount.Note = "Pirmojo užsakymo nuolaida " + percent.ToString("0.##") + " %";
        return discount;
    }
}
