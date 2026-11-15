using Pricing.Domain;
using Pricing.Domain.Discounts;
using Pricing.Domain.Models;

namespace Pricing.Tests;

// Pavyzdiniai duomenys testams.
public static class TestData
{
    public static TenantSettings StudioA()
    {
        TenantSettings settings = new TenantSettings();
        settings.TenantId = "studio-a";
        settings.VatRate = 0.21m;
        settings.VolumeTiers.Add(new VolumeTier { MinHours = 10m, Rate = 0.05m });
        settings.VolumeTiers.Add(new VolumeTier { MinHours = 20m, Rate = 0.10m });
        settings.LoyaltyRate = 0.05m;
        settings.MaxDiscountRate = 0.20m;
        return settings;
    }

    public static Client RegularClient()
    {
        return new Client { Id = "client-a-01", IsLoyal = false };
    }

    public static Client LoyalClient()
    {
        return new Client { Id = "client-a-02", IsLoyal = true };
    }

    public static Coupon Spring10()
    {
        return new Coupon { Code = "SPRING10", Rate = 0.10m, ValidUntil = new DateOnly(2026, 12, 31) };
    }

    public static Coupon Welcome15()
    {
        return new Coupon { Code = "WELCOME15", Rate = 0.15m, ValidUntil = new DateOnly(2027, 6, 30) };
    }

    public static PricingLine Dev(int minutes)
    {
        return new PricingLine { ServiceCode = "DEV", HourlyRate = 50m, Minutes = minutes };
    }

    public static PricingLine Cons(int minutes)
    {
        return new PricingLine { ServiceCode = "CONS", HourlyRate = 70m, Minutes = minutes };
    }

    public static PricingEngine CreateEngine()
    {
        List<IDiscountRule> rules = new List<IDiscountRule>();
        rules.Add(new VolumeDiscountRule());
        rules.Add(new LoyaltyDiscountRule());
        rules.Add(new CouponDiscountRule());
        return new PricingEngine(rules);
    }

    // Studio A, paprastas (ne lojalus) užsakovas, be kupono, data 2026-11-10.
    public static PricingInput StudioAInput(PricingLine line)
    {
        PricingInput input = new PricingInput();
        input.Settings = StudioA();
        input.Client = RegularClient();
        input.InvoiceDate = new DateOnly(2026, 11, 10);
        input.Lines.Add(line);
        return input;
    }
}
