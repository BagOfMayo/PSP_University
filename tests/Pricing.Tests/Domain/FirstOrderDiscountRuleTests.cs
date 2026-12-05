using Pricing.Domain;
using Pricing.Domain.Discounts;
using Pricing.Domain.Models;

namespace Pricing.Tests.Domain;

// Kokybės atributo (palaikomumo) patikrinimas: nauja taisyklė pridėta nekeičiant esamų taisyklių ir PricingEngine.
// Pirmojo užsakymo nuolaida 7 %, skaičiuojama po apimties nuolaidos, toje pačioje grupėje kaip lojalumas ir kuponas.
public class FirstOrderDiscountRuleTests
{
    private static PricingEngine CreateEngineWithFirstOrder()
    {
        List<IDiscountRule> rules = new List<IDiscountRule>();
        rules.Add(new VolumeDiscountRule());
        rules.Add(new LoyaltyDiscountRule());
        rules.Add(new CouponDiscountRule());
        rules.Add(new FirstOrderDiscountRule());
        return new PricingEngine(rules);
    }

    private static PricingInput FirstOrderInput(int minutes)
    {
        PricingInput input = TestData.StudioAInput(TestData.Dev(minutes));
        input.Settings.FirstOrderRate = 0.07m;
        input.IsFirstOrder = true;
        return input;
    }

    // Atitiktis: pirmasis užsakymas gauna 7 %. 50 - 3,50 = 46,50; PVM 9,765 -> 9,76.
    [Fact]
    public void FirstOrder_GetsSevenPercent()
    {
        PricingResult result = CreateEngineWithFirstOrder().Calculate(FirstOrderInput(60));

        AppliedDiscount discount = Assert.Single(result.Discounts);
        Assert.Equal("FIRST_ORDER", discount.Rule);
        Assert.Equal(3.50m, discount.Amount);
        Assert.Equal(46.50m, result.Net);
        Assert.Equal(56.26m, result.Total);
    }

    // Neatitiktis: ne pirmasis užsakymas - nuolaidos nėra.
    [Fact]
    public void NotFirstOrder_GetsNoDiscount()
    {
        PricingInput input = FirstOrderInput(60);
        input.IsFirstOrder = false;

        PricingResult result = CreateEngineWithFirstOrder().Calculate(input);

        Assert.Empty(result.Discounts);
        Assert.Equal(60.50m, result.Total);
    }

    // Konfliktas su lojalumu: abi skaičiuojamos nuo 475 (po apimties nuolaidos), 33,25 > 23,75 - lieka pirmojo užsakymo.
    [Fact]
    public void LoyalFirstOrder_FirstOrderBeatsLoyalty()
    {
        PricingInput input = FirstOrderInput(600);
        input.Client = TestData.LoyalClient();

        PricingResult result = CreateEngineWithFirstOrder().Calculate(input);

        Assert.Equal(2, result.Discounts.Count);
        Assert.Equal("VOLUME", result.Discounts[0].Rule);
        Assert.Equal("FIRST_ORDER", result.Discounts[1].Rule);
        Assert.Equal(33.25m, result.Discounts[1].Amount);
        SkippedDiscount skipped = Assert.Single(result.NotApplied);
        Assert.Equal("LOYALTY", skipped.Rule);
        Assert.Equal(441.75m, result.Net);
        Assert.Equal(534.52m, result.Total);
    }

    // Konfliktas su kuponu: kuponas 71,25 > 33,25 - lieka kuponas, suma kaip be naujos taisyklės.
    [Fact]
    public void FirstOrderWithCoupon_CouponWins()
    {
        PricingInput input = FirstOrderInput(600);
        input.Coupon = TestData.Welcome15();

        PricingResult result = CreateEngineWithFirstOrder().Calculate(input);

        Assert.Equal("PROMO:WELCOME15", result.Discounts[1].Rule);
        SkippedDiscount skipped = Assert.Single(result.NotApplied);
        Assert.Equal("FIRST_ORDER", skipped.Rule);
        Assert.Equal(403.75m, result.Net);
        Assert.Equal(488.54m, result.Total);
    }
}
