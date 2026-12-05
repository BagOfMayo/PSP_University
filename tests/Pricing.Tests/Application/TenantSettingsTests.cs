using Pricing.Application;
using Pricing.Application.Errors;
using Pricing.Application.Models;
using Pricing.Domain.Models;

namespace Pricing.Tests.Application;

public class TenantSettingsTests : IDisposable
{
    private readonly TestDatabase _db;
    private readonly TenantSettingsService _settings;
    private readonly InvoiceService _invoices;

    public TenantSettingsTests()
    {
        _db = new TestDatabase();
        _settings = _db.CreateSettingsService();
        _invoices = _db.CreateService();
    }

    public void Dispose()
    {
        _db.Dispose();
    }

    private static TenantRatesUpdate Rates(decimal? vat, decimal? loyalty, decimal? cap)
    {
        TenantRatesUpdate update = new TenantRatesUpdate();
        update.VatRate = vat;
        update.LoyaltyRate = loyalty;
        update.MaxDiscountRate = cap;
        return update;
    }

    // Studio A pakeičia PVM į 9 %: keičiasi tik Studio A rezultatas, Studio B lieka toks pat.
    [Fact]
    public void StudioAChangesVat_OnlyStudioAResultChanges()
    {
        PricingResult studioBBefore = _invoices.Quote(TestRequests.StudioB(), TestRequests.Request("client-b-01", "DESIGN", 900));

        _settings.UpdateRates(TestRequests.StudioA(), Rates(0.09m, 0.05m, 0.20m));

        PricingResult studioA = _invoices.Quote(TestRequests.StudioA(), TestRequests.S1());
        PricingResult studioBAfter = _invoices.Quote(TestRequests.StudioB(), TestRequests.Request("client-b-01", "DESIGN", 900));

        Assert.Equal(524.88m, studioA.Net);
        Assert.Equal(47.24m, studioA.Vat);       // 524,88 x 9 % = 47,2392
        Assert.Equal(572.12m, studioA.Total);    // buvo 635,10
        Assert.Equal(studioBBefore.Total, studioBAfter.Total);
        Assert.Equal(552.00m, studioBAfter.Total);
        Assert.Equal(0m, _settings.Get(TestRequests.StudioB()).VatRate);
    }

    [Fact]
    public void RateAboveOne_ThrowsInvalidSettings()
    {
        InvalidRequestException? error = null;
        try
        {
            _settings.UpdateRates(TestRequests.StudioA(), Rates(1.5m, 0.05m, 0.20m));
        }
        catch (InvalidRequestException ex)
        {
            error = ex;
        }

        Assert.NotNull(error);
        Assert.Equal(AppErrorCodes.InvalidSettings, error.ErrorCode);
        Assert.Equal(0.21m, _settings.Get(TestRequests.StudioA()).VatRate);
    }

    [Fact]
    public void MissingRate_ThrowsInvalidSettings()
    {
        InvalidRequestException? error = null;
        try
        {
            _settings.UpdateRates(TestRequests.StudioA(), Rates(0.21m, null, 0.20m));
        }
        catch (InvalidRequestException ex)
        {
            error = ex;
        }

        Assert.NotNull(error);
        Assert.Equal(AppErrorCodes.InvalidSettings, error.ErrorCode);
    }
}
