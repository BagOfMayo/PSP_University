using System.Globalization;
using Pricing.Domain;
using Pricing.Domain.Models;

namespace Pricing.Tests.Domain;

// Lentelės tipo testas, žadėtas I dalies 7 skyriuje: nuolaidų deriniai.
public class DiscountCombinationTests
{
    [Theory]
    [InlineData(60,    false,   null,        "50.00",   "60.50")]   // jokios nuolaidos
    [InlineData(60,    true,    null,        "47.50",   "57.48")]   // tik lojalumas (PVM 9,975 -> 9,98)
    [InlineData(60,    false,   "SPRING10",  "45.00",   "54.45")]   // tik kuponas
    [InlineData(60,    true,    "SPRING10",  "45.00",   "54.45")]   // kuponas 5,00 laimi prieš lojalumą 2,50
    [InlineData(585,   true,    null,        "463.12",  "560.38")]  // 9,75 val. - pakopa nepasiekta; 24,375 -> 24,38
    [InlineData(600,   true,    null,        "451.25",  "546.01")]  // lygiai 10 val.: 5 % pakopa + lojalumas
    [InlineData(600,   true,    "WELCOME15", "403.75",  "488.54")]  // 5 % pakopa + kuponas, riba nepasiekta
    [InlineData(1200,  false,   "SPRING10",  "810.00",  "980.10")]  // lygiai 20 val.: 10 % pakopa + kuponas, 190 < riba 200
    [InlineData(1200,  true,    "WELCOME15", "800.00",  "968.00")]  // S2: riba 200 pasiekta
    [InlineData(2400,  true,    "WELCOME15", "1600.00", "1936.00")] // riba 400: kuponas 270 -> 200
    public void DiscountCombination_MatchesHandCalculation(int minutes, bool isLoyal, string? promoCode, string expectedNet, string expectedTotal)
    {
        PricingInput input = TestData.StudioAInput(TestData.Dev(minutes));
        if (isLoyal)
        {
            input.Client = TestData.LoyalClient();
        }
        if (promoCode == "SPRING10")
        {
            input.Coupon = TestData.Spring10();
        }
        if (promoCode == "WELCOME15")
        {
            input.Coupon = TestData.Welcome15();
        }

        PricingResult result = TestData.CreateEngine().Calculate(input);

        Assert.Equal(decimal.Parse(expectedNet, CultureInfo.InvariantCulture), result.Net);
        Assert.Equal(decimal.Parse(expectedTotal, CultureInfo.InvariantCulture), result.Total);
        
        decimal totalDiscount = result.Subtotal - result.Net;
        decimal cap = Money.Round2(result.Subtotal * input.Settings.MaxDiscountRate);
        Assert.True(totalDiscount <= cap);
        Assert.True(result.Net >= 0);
    }
}