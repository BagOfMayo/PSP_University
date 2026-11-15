using Pricing.Domain.Models;

namespace Pricing.Domain.Discounts;

public class VolumeDiscountRule : IDiscountRule
{
    public string Code { get; } = "VOLUME";
    
    public int Priority { get; } = 10;

    public string Group { get; } = DiscountGroups.None;

    public AppliedDiscount? Evaluate(DiscountContext context)
    {
        VolumeTier? bestTier = null;

        foreach (VolumeTier tier in context.Input.Settings.VolumeTiers)
        {
            bool tierReached = tier.MinHours <= context.TotalBilledHours;
            if (!tierReached)
            {
                continue;
            }

            if (bestTier == null || tier.MinHours > bestTier.MinHours)
            {
                bestTier = tier;
            }
        }

        if (bestTier == null)
        {
            return null;
        }

        decimal amount = Money.Round2(context.Subtotal * bestTier.Rate);
        decimal percent = bestTier.Rate * 100;

        AppliedDiscount discount = new AppliedDiscount();
        discount.Rule = Code;
        discount.RequestedAmount = amount;
        discount.Amount = amount;
        discount.Note = "Apimties nuolaida " + percent.ToString("0.##") + " % (nuo " + bestTier.MinHours.ToString("0.##") + " val.)";
        return discount;
    }
}
