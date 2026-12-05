using Pricing.Domain;
using Pricing.Domain.Errors;
using Pricing.Domain.Models;

namespace Pricing.Tests.Domain;

public class PricingEngineTests
{
    // S1. Įprastas atvejis (I dalies 3 skyrius). Laukiamos reikšmės apskaičiuotos ranka.
    [Fact]
    public void S1_NormalCase_ReturnsFullBreakdown()
    {
        PricingInput input = new PricingInput();
        input.Settings = TestData.StudioA();
        input.Lines.Add(TestData.Dev(490));
        input.Lines.Add(TestData.Cons(120));

        PricingResult result = TestData.CreateEngine().Calculate(input);

        Assert.Equal(495, result.Lines[0].BilledMinutes);   // R1: 490 -> 495
        Assert.Equal(412.50m, result.Lines[0].Amount);      // 8,25 val. x 50
        Assert.Equal(140.00m, result.Lines[1].Amount);      // 2 val. x 70
        Assert.Equal(552.50m, result.Subtotal);

        Assert.Single(result.Discounts);                     // 10,25 val. -> pakopa "nuo 10 val."
        Assert.Equal("VOLUME", result.Discounts[0].Rule);
        Assert.Equal(27.62m, result.Discounts[0].Amount);   // 27,625 -> 27,62 (R6, iki lyginio)

        Assert.Equal(524.88m, result.Net);
        Assert.Equal(110.22m, result.Vat);                  // 110,2248 -> 110,22
        Assert.Equal(635.10m, result.Total);
    }

    // R2 riba imtinai: lygiai 10 val. jau gauna 5 %.
    [Fact]
    public void ExactlyTenHours_GetsFivePercentTier()
    {
        PricingInput input = TestData.StudioAInput(TestData.Dev(600));

        PricingResult result = TestData.CreateEngine().Calculate(input);

        Assert.Equal(500.00m, result.Subtotal);
        Assert.Single(result.Discounts);
        Assert.Equal(25.00m, result.Discounts[0].Amount);
    }

    // R2: 9,75 val. nepasiekia jokios pakopos.
    [Fact]
    public void BelowFirstTier_GetsNoVolumeDiscount()
    {
        PricingInput input = TestData.StudioAInput(TestData.Dev(585));

        PricingResult result = TestData.CreateEngine().Calculate(input);

        Assert.Empty(result.Discounts);
        Assert.Equal(487.50m, result.Net);
    }

    // R2: kai pasiektos kelios pakopos, taikoma tik aukščiausia (20 val. -> 10 %, ne 5 %).
    [Fact]
    public void TwentyHours_GetsOnlyHighestTier()
    {
        PricingInput input = TestData.StudioAInput(TestData.Dev(1200));

        PricingResult result = TestData.CreateEngine().Calculate(input);

        Assert.Single(result.Discounts);
        Assert.Equal(100.00m, result.Discounts[0].Amount);
        Assert.Equal(900.00m, result.Net);
    }

    // R1: 1 min apmokestinama kaip 15 min.
    [Fact]
    public void OneMinute_IsBilledAsFifteenMinutes()
    {
        PricingInput input = TestData.StudioAInput(TestData.Dev(1));

        PricingResult result = TestData.CreateEngine().Calculate(input);

        Assert.Equal(15, result.Lines[0].BilledMinutes);
        Assert.Equal(12.50m, result.Lines[0].Amount);
    }

    // R1: laikas <= 0 yra klaida.
    [Fact]
    public void ZeroMinutes_ThrowsInvalidMinutes()
    {
        PricingInput input = TestData.StudioAInput(TestData.Dev(0));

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
        Assert.Equal(ErrorCodes.InvalidMinutes, error.ErrorCode);
    }

    // Be eilučių kainos apskaičiuoti negalima.
    [Fact]
    public void NoLines_ThrowsEmptyLines()
    {
        PricingInput input = new PricingInput();
        input.Settings = TestData.StudioA();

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
        Assert.Equal(ErrorCodes.EmptyLines, error.ErrorCode);
    }

    // Per didelis laikas atmetamas, kad skaičius neišeitų už int ribų.
    [Fact]
    public void HugeMinutes_ThrowsInvalidMinutes()
    {
        PricingInput input = TestData.StudioAInput(TestData.Dev(int.MaxValue));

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
        Assert.Equal(ErrorCodes.InvalidMinutes, error.ErrorCode);
    }
}
