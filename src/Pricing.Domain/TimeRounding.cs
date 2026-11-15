using Pricing.Domain.Errors;

namespace Pricing.Domain;

public static class TimeRounding
{
    public const int BillingUnitMinutes = 15;
    
    public static int RoundUpToBillingUnit(int minutes)
    {
        if (minutes <= 0)
        {
            throw new PricingException(ErrorCodes.InvalidMinutes, "Eilutės laikas turi būti didesnis už 0 min.");
        }

        int remainder = minutes % BillingUnitMinutes;
        if (remainder == 0)
        {
            return minutes;
        }

        return minutes + (BillingUnitMinutes - remainder);
    }
}
