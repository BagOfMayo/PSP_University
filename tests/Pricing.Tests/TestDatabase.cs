using Microsoft.Data.Sqlite;
using Pricing.Application;
using Pricing.Infrastructure;

namespace Pricing.Tests;

public class TestDatabase : IDisposable
{
    private readonly SqliteConnection _keepAlive;

    public SqliteDatabase Database { get; }

    public TestDatabase()
    {
        string name = "pricing-test-" + Guid.NewGuid().ToString("N");
        string connectionString = "Data Source=" + name + ";Mode=Memory;Cache=Shared";

        _keepAlive = new SqliteConnection(connectionString);
        _keepAlive.Open();

        Database = new SqliteDatabase(connectionString);
        Database.EnsureCreated();
        Database.SeedIfEmpty();
    }
    
    public InvoiceService CreateService()
    {
        SqlitePricingDataRepository pricingData = new SqlitePricingDataRepository(Database);
        SqliteInvoiceRepository invoices = new SqliteInvoiceRepository(Database);
        return new InvoiceService(pricingData, invoices, TestData.CreateEngine());
    }

    public TenantSettingsService CreateSettingsService()
    {
        return new TenantSettingsService(new SqlitePricingDataRepository(Database));
    }

    public AuthService CreateAuthService()
    {
        return new AuthService(new SqliteUserRepository(Database));
    }

    public void Dispose()
    {
        _keepAlive.Dispose();
    }
}
