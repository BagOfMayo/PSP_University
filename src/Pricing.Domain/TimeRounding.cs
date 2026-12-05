using Pricing.Domain.Errors;

namespace Pricing.Domain;

public static class TimeRounding
{
    public const int BillingUnitMinutes = 15;
    public const int MaxMinutes = 100000;
    
    public static int RoundUpToBillingUnit(int minutes)
    {
        if (minutes <= 0)
        {
            throw new PricingException(ErrorCodes.InvalidMinutes, "Eilutės laikas turi būti didesnis už 0 min.");
        }

        if (minutes > MaxMinutes)
        {
            throw new PricingException(ErrorCodes.InvalidMinutes, "Eilutės laikas negali viršyti " + MaxMinutes + " min.");
        }

        int remainder = minutes % BillingUnitMinutes;
        if (remainder == 0)
        {
            return minutes;
        }

        return minutes + (BillingUnitMinutes - remainder);
    }
}
