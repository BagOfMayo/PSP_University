using Pricing.Domain.Errors;
using Pricing.Domain.Models;

namespace Pricing.Domain.Discounts;

public class CouponDiscountRule : IDiscountRule
{
    public string Code { get; } = "PROMO";
    
    public int Priority { get; } = 20;

    public string Group { get; } = DiscountGroups.Personal;

    public AppliedDiscount? Evaluate(DiscountContext context)
    {
        Coupon? coupon = context.Input.Coupon;
        if (coupon == null)
        {
            return null;
        }
        
        if (context.Input.InvoiceDate > coupon.ValidUntil)
        {
            throw new PricingException(ErrorCodes.PromoExpired,
                "Kuponas " + coupon.Code + " galiojo iki " + coupon.ValidUntil.ToString("yyyy-MM-dd") + ".");
        }

        decimal amount = Money.Round2(context.AmountAfterPreviousDiscounts * coupon.Rate);
        decimal percent = coupon.Rate * 100;

        AppliedDiscount discount = new AppliedDiscount();
        discount.Rule = Code + ":" + coupon.Code;
        discount.RequestedAmount = amount;
        discount.Amount = amount;
        discount.Note = "Kuponas " + coupon.Code + " " + percent.ToString("0.##") + " %";
        return discount;
    }
}
