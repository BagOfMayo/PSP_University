using Pricing.Domain;

namespace Pricing.Tests.Domain;

public class MoneyTests
{
    // R6: vidurio reikšmė apvalinama iki artimiausio lyginio skaitmens.
    [Fact]
    public void Round2_MidpointGoesToEvenDigit()
    {
        Assert.Equal(27.62m, Money.Round2(27.625m));
        Assert.Equal(27.64m, Money.Round2(27.635m));
        Assert.Equal(110.22m, Money.Round2(110.2248m));
    }
}
