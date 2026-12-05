using Pricing.Application;
using Pricing.Application.Models;
using Pricing.Domain;
using Pricing.Domain.Discounts;
using Pricing.Domain.Models;
using Pricing.Infrastructure;

namespace Pricing.Tests.Application;

public class FirstOrderFlowTests : IDisposable
{
    private readonly TestDatabase _db;
    private readonly InvoiceService _service;
    private readonly TenantSettingsService _settings;

    public FirstOrderFlowTests()
    {
        _db = new TestDatabase();

        List<IDiscountRule> rules = new List<IDiscountRule>();
        rules.Add(new VolumeDiscountRule());
        rules.Add(new LoyaltyDiscountRule());
        rules.Add(new CouponDiscountRule());
        rules.Add(new FirstOrderDiscountRule());

        _service = new InvoiceService(new SqlitePricingDataRepository(_db.Database), new SqliteInvoiceRepository(_db.Database), new PricingEngine(rules));
        _settings = _db.CreateSettingsService();
    }

    public void Dispose()
    {
        _db.Dispose();
    }

    // Studio A įjungia 7 %: pirmoji sąskaita gauna nuolaidą, antroji to paties užsakovo - ne; Studio B nepaveikta.
    [Fact]
    public void OnlyFirstInvoiceOfClient_GetsDiscount_AndOnlyInStudioA()
    {
        TenantRatesUpdate update = new TenantRatesUpdate();
        update.VatRate = 0.21m;
        update.LoyaltyRate = 0.05m;
        update.MaxDiscountRate = 0.20m;
        update.FirstOrderRate = 0.07m;
        _settings.UpdateRates(TestRequests.StudioA(), update);

        Invoice first = _service.Save(TestRequests.StudioA(), TestRequests.Request("client-a-01", "DEV", 60));
        Invoice second = _service.Save(TestRequests.StudioA(), TestRequests.Request("client-a-01", "DEV", 60));
        PricingResult studioB = _service.Quote(TestRequests.StudioB(), TestRequests.Request("client-b-01", "DESIGN", 900));

        Assert.Equal("FIRST_ORDER", Assert.Single(first.Result.Discounts).Rule);
        Assert.Equal(56.26m, first.Result.Total);
        Assert.Empty(second.Result.Discounts);
        Assert.Equal(60.50m, second.Result.Total);
        Assert.Equal(552.00m, studioB.Total);
    }
}
