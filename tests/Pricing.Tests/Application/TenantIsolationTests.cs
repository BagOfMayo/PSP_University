using Microsoft.Data.Sqlite;
using Pricing.Application;
using Pricing.Application.Errors;
using Pricing.Application.Models;

namespace Pricing.Tests.Application;

// S4 ir I dalies antrasis kokybės atributas: iš Studio B bandoma skaityti, išvardyti ir keisti
// Studio A įrašus, naudojant tikrus Studio A identifikatorius. Testai eina per tikrą SQLite DB.
public class TenantIsolationTests : IDisposable
{
    private readonly TestDatabase _db;
    private readonly InvoiceService _service;
    private readonly int _studioAInvoiceId;

    public TenantIsolationTests()
    {
        _db = new TestDatabase();
        _service = _db.CreateService();

        // Pradinė sąlyga: Studio A išsaugojo sąskaitą (ID = X).
        _studioAInvoiceId = _service.Save(TestRequests.StudioA(), TestRequests.S1()).Id;
    }

    public void Dispose()
    {
        _db.Dispose();
    }

    // S4 (1 dalis): Studio B negali atidaryti Studio A sąskaitos, nors žino jos ID.
    [Fact]
    public void S4_StudioBCannotReadStudioAInvoice()
    {
        NotFoundException? error = null;
        try
        {
            _service.Get(TestRequests.StudioB(), _studioAInvoiceId);
        }
        catch (NotFoundException ex)
        {
            error = ex;
        }

        Assert.NotNull(error);
        Assert.Equal(AppErrorCodes.NotFound, error.ErrorCode);

        // Savininkas sąskaitą mato - vadinasi, ji tikrai egzistuoja.
        Assert.Equal(635.10m, _service.Get(TestRequests.StudioA(), _studioAInvoiceId).Result.Total);
    }

    // S4 (2 dalis): Studio B kainoraštyje nėra DEV.
    [Fact]
    public void S4_StudioBCannotUseStudioAService()
    {
        NotFoundException? error = null;
        try
        {
            _service.Quote(TestRequests.StudioB(), TestRequests.Request("client-b-01", "DEV", 60));
        }
        catch (NotFoundException ex)
        {
            error = ex;
        }

        Assert.NotNull(error);
        Assert.Equal(AppErrorCodes.ServiceNotFound, error.ErrorCode);
    }

    [Fact]
    public void StudioBListDoesNotContainStudioAInvoices()
    {
        Assert.Empty(_service.List(TestRequests.StudioB()));
        Assert.Single(_service.List(TestRequests.StudioA()));
    }

    // Keitimas: Studio B negali anuliuoti Studio A sąskaitos, o Studio A duomenys nepasikeičia.
    [Fact]
    public void StudioBCannotVoidStudioAInvoice()
    {
        NotFoundException? error = null;
        try
        {
            _service.Void(TestRequests.StudioB(), _studioAInvoiceId);
        }
        catch (NotFoundException ex)
        {
            error = ex;
        }

        Assert.NotNull(error);
        Assert.Equal(AppErrorCodes.NotFound, error.ErrorCode);
        Assert.Equal(InvoiceStatus.Issued, _service.Get(TestRequests.StudioA(), _studioAInvoiceId).Status);
    }

    [Fact]
    public void StudioBCannotUseStudioAClient()
    {
        NotFoundException? error = null;
        try
        {
            _service.Quote(TestRequests.StudioB(), TestRequests.Request("client-a-01", "DESIGN", 60));
        }
        catch (NotFoundException ex)
        {
            error = ex;
        }

        Assert.NotNull(error);
        Assert.Equal(AppErrorCodes.ClientNotFound, error.ErrorCode);
    }

    // R5 (pirma dalis): kuponas WELCOME15 priklauso Studio A, todėl Studio B jo neranda.
    [Fact]
    public void StudioBCannotUseStudioACoupon()
    {
        QuoteRequest request = TestRequests.Request("client-b-01", "DESIGN", 60);
        request.PromoCode = "WELCOME15";

        NotFoundException? error = null;
        try
        {
            _service.Quote(TestRequests.StudioB(), request);
        }
        catch (NotFoundException ex)
        {
            error = ex;
        }

        Assert.NotNull(error);
        Assert.Equal(AppErrorCodes.PromoNotFound, error.ErrorCode);
    }

    // Be nuomininko konteksto veiksmo atlikti negalima: TenantContext be ID nesukuriamas.
    [Fact]
    public void TenantContextWithoutTenantId_IsRejected()
    {
        ArgumentException? error = null;
        try
        {
            new TenantContext("   ");
        }
        catch (ArgumentException ex)
        {
            error = ex;
        }

        Assert.NotNull(error);
    }

    // Antras apsaugos sluoksnis: net apėjus kodą, DB neleidžia sąskaitos be tenant_id.
    [Fact]
    public void InvoiceWithoutTenantId_IsRejectedByDatabase()
    {
        SqliteException? error = null;
        try
        {
            using SqliteConnection connection = _db.Database.OpenConnection();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText =
                "INSERT INTO invoices (client_id, invoice_date, status, total, result_json) " +
                "VALUES ('client-a-01', '2026-11-10', 'ISSUED', '0', '{}')";
            command.ExecuteNonQuery();
        }
        catch (SqliteException ex)
        {
            error = ex;
        }

        Assert.NotNull(error);
        Assert.Single(_service.List(TestRequests.StudioA()));
    }
}
