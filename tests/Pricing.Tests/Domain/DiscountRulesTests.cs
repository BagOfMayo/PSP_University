using Pricing.Domain.Errors;
using Pricing.Domain.Models;

namespace Pricing.Tests.Domain;

public class DiscountRulesTests
{
    // S2. Ribinis atvejis / konfliktas (I dalies 3 skyrius):
    // lojalumas 45 prieš kuponą 135 -> kuponas (R3); 100 + 135 > riba 200 -> kuponas sumažinamas iki 100 (R4).
    [Fact]
    public void S2_LoyaltyVsCouponWithCap_Returns968()
    {
        PricingInput input = TestData.StudioAInput(TestData.Dev(1200));
        input.Client = TestData.LoyalClient();
        input.Coupon = TestData.Welcome15();

        PricingResult result = TestData.CreateEngine().Calculate(input);

        Assert.Equal(1000.00m, result.Subtotal);
        Assert.Equal(2, result.Discounts.Count);

        Assert.Equal("VOLUME", result.Discounts[0].Rule);
        Assert.Equal(100.00m, result.Discounts[0].Amount);

        Assert.Equal("PROMO:WELCOME15", result.Discounts[1].Rule);
        Assert.Equal(135.00m, result.Discounts[1].RequestedAmount);
        Assert.Equal(100.00m, result.Discounts[1].Amount);

        Assert.Single(result.NotApplied);
        Assert.Equal("LOYALTY", result.NotApplied[0].Rule);

        Assert.Equal(800.00m, result.Net);
        Assert.Equal(168.00m, result.Vat);
        Assert.Equal(968.00m, result.Total);
    }

    // S3. Klaida: SPRING10 galiojo iki 2026-12-31, sąskaitos data 2027-01-10 (R5).
    [Fact]
    public void S3_ExpiredCoupon_ThrowsPromoExpired()
    {
        PricingInput input = TestData.StudioAInput(TestData.Dev(60));
        input.InvoiceDate = new DateOnly(2027, 1, 10);
        input.Coupon = TestData.Spring10();

        PricingException? error = null;
        try
        {
            TestData.CreateEngine().Calculate(input);
        }
        catch (PricingException ex)
        {
            error = ex;
        }

        Assert.NotNull(error);
        Assert.Equal(ErrorCodes.PromoExpired, error.ErrorCode);
    }

    // R5 riba: paskutinę galiojimo dieną kuponas dar taikomas.
    [Fact]
    public void CouponOnLastValidDay_IsApplied()
    {
        PricingInput input = TestData.StudioAInput(TestData.Dev(60));
        input.InvoiceDate = new DateOnly(2026, 12, 31);
        input.Coupon = TestData.Spring10();

        PricingResult result = TestData.CreateEngine().Calculate(input);

        Assert.Single(result.Discounts);
        Assert.Equal("PROMO:SPRING10", result.Discounts[0].Rule);
        Assert.Equal(5.00m, result.Discounts[0].Amount);
        Assert.Equal(54.45m, result.Total);
    }

    // Lojalumas be kupono: skaičiuojamas nuo sumos po apimties nuolaidos (475 x 5 % = 23,75), riba nepasiekta.
    [Fact]
    public void LoyaltyWithoutCoupon_IsAppliedAfterVolume()
    {
        PricingInput input = TestData.StudioAInput(TestData.Dev(600));
        input.Client = TestData.LoyalClient();

        PricingResult result = TestData.CreateEngine().Calculate(input);

        Assert.Equal(2, result.Discounts.Count);
        Assert.Equal(25.00m, result.Discounts[0].Amount);
        Assert.Equal("LOYALTY", result.Discounts[1].Rule);
        Assert.Equal(23.75m, result.Discounts[1].Amount);
        Assert.Equal(23.75m, result.Discounts[1].RequestedAmount);
        Assert.Empty(result.NotApplied);
        Assert.Equal(451.25m, result.Net);
        Assert.Equal(546.01m, result.Total);
    }

    // R3 lygiu atveju: lojalumas 5 % ir kuponas 5 % duoda po 2,50 -> taikomas kuponas.
    [Fact]
    public void EqualLoyaltyAndCoupon_CouponWins()
    {
        PricingInput input = TestData.StudioAInput(TestData.Dev(60));
        input.Client = TestData.LoyalClient();
        input.Coupon = new Coupon { Code = "SAME5", Rate = 0.05m, ValidUntil = new DateOnly(2027, 1, 1) };

        PricingResult result = TestData.CreateEngine().Calculate(input);

        Assert.Single(result.Discounts);
        Assert.Equal("PROMO:SAME5", result.Discounts[0].Rule);
        Assert.Equal(2.50m, result.Discounts[0].Amount);
        Assert.Single(result.NotApplied);
        Assert.Equal("LOYALTY", result.NotApplied[0].Rule);
    }

    // R4, kai riba mažesnė už pačią apimties nuolaidą: 100 sumažinama iki 50 (5 % nuo 1000).
    [Fact]
    public void VolumeDiscountAboveCap_IsReducedToCap()
    {
        PricingInput input = TestData.StudioAInput(TestData.Dev(1200));
        input.Settings.MaxDiscountRate = 0.05m;

        PricingResult result = TestData.CreateEngine().Calculate(input);

        Assert.Single(result.Discounts);
        Assert.Equal(100.00m, result.Discounts[0].RequestedAmount);
        Assert.Equal(50.00m, result.Discounts[0].Amount);
        Assert.Equal(950.00m, result.Net);
    }
}
