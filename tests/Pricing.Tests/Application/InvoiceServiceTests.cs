using Pricing.Application;
using Pricing.Application.Errors;
using Pricing.Application.Models;
using Pricing.Domain.Errors;
using Pricing.Domain.Models;

namespace Pricing.Tests.Application;

// Visas kelias: užklausa -> nuomininko duomenys iš DB -> PricingEngine -> išsaugojimas -> nuskaitymas.
public class InvoiceServiceTests : IDisposable
{
    private readonly TestDatabase _db;
    private readonly InvoiceService _service;

    public InvoiceServiceTests()
    {
        _db = new TestDatabase();
        _service = _db.CreateService();
    }

    public void Dispose()
    {
        _db.Dispose();
    }

    // S2 per DB: kainos ir taisyklės imamos iš pradinių duomenų, išsaugota kopija nuskaitoma nepakitusi.
    [Fact]
    public void S2_SavedInvoice_CanBeReadBackWithSameBreakdown()
    {
        Invoice saved = _service.Save(TestRequests.StudioA(), TestRequests.S2());

        Invoice loaded = _service.Get(TestRequests.StudioA(), saved.Id);

        Assert.Equal("studio-a", loaded.TenantId);
        Assert.Equal("client-a-02", loaded.ClientId);
        Assert.Equal(InvoiceStatus.Issued, loaded.Status);
        Assert.Equal(968.00m, loaded.Result.Total);
        Assert.Equal(2, loaded.Result.Discounts.Count);
        Assert.Equal(135.00m, loaded.Result.Discounts[1].RequestedAmount);
        Assert.Equal(100.00m, loaded.Result.Discounts[1].Amount);
        Assert.Equal("LOYALTY", loaded.Result.NotApplied[0].Rule);
    }

    // S3: klaida, ir sąskaita neišsaugoma.
    [Fact]
    public void S3_ExpiredCoupon_SavesNothing()
    {
        PricingException? error = null;
        try
        {
            _service.Save(TestRequests.StudioA(), TestRequests.S3());
        }
        catch (PricingException ex)
        {
            error = ex;
        }

        Assert.NotNull(error);
        Assert.Equal(ErrorCodes.PromoExpired, error.ErrorCode);
        Assert.Empty(_service.List(TestRequests.StudioA()));
    }

    // Kiekvienas nuomininkas turi savo taisykles: Studio B - pakopa nuo 15 val. 8 %, PVM 0 %.
    [Fact]
    public void StudioB_UsesItsOwnRules()
    {
        PricingResult result = _service.Quote(TestRequests.StudioB(), TestRequests.Request("client-b-01", "DESIGN", 900));

        Assert.Equal(600.00m, result.Subtotal);        // 15 val. x 40
        Assert.Single(result.Discounts);
        Assert.Equal(48.00m, result.Discounts[0].Amount); // 8 %
        Assert.Equal(0m, result.Vat);
        Assert.Equal(552.00m, result.Total);
    }

    [Fact]
    public void UnknownTenant_ThrowsTenantNotFound()
    {
        NotFoundException? error = null;
        try
        {
            _service.Quote(new TenantContext("studio-x"), TestRequests.S1());
        }
        catch (NotFoundException ex)
        {
            error = ex;
        }

        Assert.NotNull(error);
        Assert.Equal(AppErrorCodes.TenantNotFound, error.ErrorCode);
    }

    [Fact]
    public void OwnInvoice_CanBeVoided()
    {
        Invoice saved = _service.Save(TestRequests.StudioA(), TestRequests.S1());

        _service.Void(TestRequests.StudioA(), saved.Id);

        Assert.Equal(InvoiceStatus.Void, _service.Get(TestRequests.StudioA(), saved.Id).Status);
    }
}
