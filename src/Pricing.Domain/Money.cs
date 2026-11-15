namespace Pricing.Domain;

public static class Money
{
    public static decimal Round2(decimal amount)
    {
        return Math.Round(amount, 2, MidpointRounding.ToEven);
    }
}
