using Pricing.Application;
using Pricing.Application.Errors;
using Pricing.Application.Models;
using Pricing.Domain.Models;

namespace Pricing.Tests.Application;

// Antrasis kokybės atributas (izoliacija), parametrizuotas rinkinys iš I dalies plano:
// kiekvienas paslaugų sluoksnio veiksmas, priimantis įrašo identifikatorių, iš Studio B
// bandomas su tikrais Studio A identifikatoriais ir turi atmesti įrašą.
public class IsolationMatrixTests : IDisposable
{
    private readonly TestDatabase _db;
    private readonly InvoiceService _service;
    private readonly TenantSettingsService _settings;
    private readonly int _studioAInvoiceId;

    public IsolationMatrixTests()
    {
        _db = new TestDatabase();
        _service = _db.CreateService();
        _settings = _db.CreateSettingsService();
        _studioAInvoiceId = _service.Save(TestRequests.StudioA(), TestRequests.S1()).Id;
    }

    public void Dispose()
    {
        _db.Dispose();
    }

    [Theory]
    [InlineData("GetInvoice", AppErrorCodes.NotFound)]
    [InlineData("VoidInvoice", AppErrorCodes.NotFound)]
    [InlineData("QuoteWithClient", AppErrorCodes.ClientNotFound)]
    [InlineData("QuoteWithService", AppErrorCodes.ServiceNotFound)]
    [InlineData("QuoteWithCoupon", AppErrorCodes.PromoNotFound)]
    [InlineData("SaveWithClient", AppErrorCodes.ClientNotFound)]
    [InlineData("SaveWithService", AppErrorCodes.ServiceNotFound)]
    [InlineData("SaveWithCoupon", AppErrorCodes.PromoNotFound)]
    public void StudioB_CannotUseStudioARecord(string action, string expectedError)
    {
        NotFoundException? error = null;
        try
        {
            RunAsStudioB(action);
        }
        catch (NotFoundException ex)
        {
            error = ex;
        }

        Assert.NotNull(error);
        Assert.Equal(expectedError, error.ErrorCode);

        // Studio A duomenys nepakito, o Studio B nieko neišsaugojo.
        Assert.Equal(InvoiceStatus.Issued, _service.Get(TestRequests.StudioA(), _studioAInvoiceId).Status);
        Assert.Single(_service.List(TestRequests.StudioA()));
        Assert.Empty(_service.List(TestRequests.StudioB()));
    }

    // Sąrašas grąžina tik savo nuomininko įrašus.
    [Fact]
    public void StudioB_List_ContainsNoStudioAInvoices()
    {
        Assert.Empty(_service.List(TestRequests.StudioB()));
        Assert.Single(_service.List(TestRequests.StudioA()));
    }

    // Nustatymų keitimas paveikia tik prisijungusio naudotojo nuomininką.
    [Fact]
    public void StudioB_SettingsUpdate_DoesNotChangeStudioA()
    {
        TenantRatesUpdate update = new TenantRatesUpdate();
        update.VatRate = 0.09m;
        update.LoyaltyRate = 0.50m;
        update.MaxDiscountRate = 1m;
        update.FirstOrderRate = 0.50m;
        _settings.UpdateRates(TestRequests.StudioB(), update);

        TenantSettings studioA = _settings.Get(TestRequests.StudioA());
        Assert.Equal(0.21m, studioA.VatRate);
        Assert.Equal(0.05m, studioA.LoyaltyRate);
        Assert.Equal(0.20m, studioA.MaxDiscountRate);
        Assert.Equal(0m, studioA.FirstOrderRate);
        Assert.Equal(635.10m, _service.Quote(TestRequests.StudioA(), TestRequests.S1()).Total);
    }

    private void RunAsStudioB(string action)
    {
        TenantContext studioB = TestRequests.StudioB();

        if (action == "GetInvoice")
        {
            _service.Get(studioB, _studioAInvoiceId);
        }
        else if (action == "VoidInvoice")
        {
            _service.Void(studioB, _studioAInvoiceId);
        }
        else if (action == "QuoteWithClient")
        {
            _service.Quote(studioB, TestRequests.Request("client-a-01", "DESIGN", 60));
        }
        else if (action == "QuoteWithService")
        {
            _service.Quote(studioB, TestRequests.Request("client-b-01", "DEV", 60));
        }
        else if (action == "QuoteWithCoupon")
        {
            _service.Quote(studioB, StudioBRequestWithStudioACoupon());
        }
        else if (action == "SaveWithClient")
        {
            _service.Save(studioB, TestRequests.Request("client-a-01", "DESIGN", 60));
        }
        else if (action == "SaveWithService")
        {
            _service.Save(studioB, TestRequests.Request("client-b-01", "DEV", 60));
        }
        else if (action == "SaveWithCoupon")
        {
            _service.Save(studioB, StudioBRequestWithStudioACoupon());
        }
        else
        {
            throw new ArgumentException("Nežinomas veiksmas: " + action);
        }
    }

    private static QuoteRequest StudioBRequestWithStudioACoupon()
    {
        QuoteRequest request = TestRequests.Request("client-b-01", "DESIGN", 60);
        request.PromoCode = "SPRING10";
        return request;
    }
}
