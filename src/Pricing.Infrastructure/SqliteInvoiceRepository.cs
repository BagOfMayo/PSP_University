using System.Text.Json;
using Microsoft.Data.Sqlite;
using Pricing.Application;
using Pricing.Application.Models;
using Pricing.Application.Repositories;
using Pricing.Domain.Models;

namespace Pricing.Infrastructure;

public class SqliteInvoiceRepository : IInvoiceRepository
{
    private const string SelectColumns = "SELECT id, tenant_id, client_id, invoice_date, status, result_json FROM invoices";

    private readonly SqliteDatabase _database;

    public SqliteInvoiceRepository(SqliteDatabase database)
    {
        _database = database;
    }

    public int Add(TenantContext tenant, Invoice invoice)
    {
        using SqliteConnection connection = _database.OpenConnection();

        using SqliteCommand insert = connection.CreateCommand();
        insert.CommandText =
            "INSERT INTO invoices (tenant_id, client_id, invoice_date, status, total, result_json) " +
            "VALUES ($tenantId, $clientId, $invoiceDate, $status, $total, $resultJson)";
        // TenantId imamas iš konteksto, ne iš invoice objekto.
        insert.Parameters.AddWithValue("$tenantId", tenant.TenantId);
        insert.Parameters.AddWithValue("$clientId", invoice.ClientId);
        insert.Parameters.AddWithValue("$invoiceDate", DbValues.FromDate(invoice.InvoiceDate));
        insert.Parameters.AddWithValue("$status", invoice.Status);
        insert.Parameters.AddWithValue("$total", DbValues.FromDecimal(invoice.Result.Total));
        insert.Parameters.AddWithValue("$resultJson", JsonSerializer.Serialize(invoice.Result));
        insert.ExecuteNonQuery();

        using SqliteCommand lastId = connection.CreateCommand();
        lastId.CommandText = "SELECT last_insert_rowid()";
        return Convert.ToInt32(lastId.ExecuteScalar());
    }

    public Invoice? FindById(TenantContext tenant, int id)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = SelectColumns + " WHERE id = $id AND tenant_id = $tenantId";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$tenantId", tenant.TenantId);

        using SqliteDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return ReadInvoice(reader);
    }

    public List<Invoice> ListAll(TenantContext tenant)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = SelectColumns + " WHERE tenant_id = $tenantId ORDER BY id";
        command.Parameters.AddWithValue("$tenantId", tenant.TenantId);

        List<Invoice> invoices = new List<Invoice>();
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            invoices.Add(ReadInvoice(reader));
        }

        return invoices;
    }

    public bool MarkVoid(TenantContext tenant, int id)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "UPDATE invoices SET status = $status WHERE id = $id AND tenant_id = $tenantId";
        command.Parameters.AddWithValue("$status", InvoiceStatus.Void);
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$tenantId", tenant.TenantId);

        // Kito nuomininko sąskaitai sąlyga neatitinka nė vienos eilutės -> pakeista 0 eilučių.
        int changedRows = command.ExecuteNonQuery();
        return changedRows > 0;
    }

    public int CountIssuedForClient(TenantContext tenant, string clientId)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            "SELECT COUNT(*) FROM invoices WHERE tenant_id = $tenantId AND client_id = $clientId AND status = $status";
        command.Parameters.AddWithValue("$tenantId", tenant.TenantId);
        command.Parameters.AddWithValue("$clientId", clientId);
        command.Parameters.AddWithValue("$status", InvoiceStatus.Issued);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static Invoice ReadInvoice(SqliteDataReader reader)
    {
        Invoice invoice = new Invoice();
        invoice.Id = (int)reader.GetInt64(0);
        invoice.TenantId = reader.GetString(1);
        invoice.ClientId = reader.GetString(2);
        invoice.InvoiceDate = DbValues.ToDate(reader.GetString(3));
        invoice.Status = reader.GetString(4);

        PricingResult? result = JsonSerializer.Deserialize<PricingResult>(reader.GetString(5));
        if (result != null)
        {
            invoice.Result = result;
        }

        return invoice;
    }
}
