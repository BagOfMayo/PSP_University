using Microsoft.Data.Sqlite;
using Pricing.Application;
using Pricing.Application.Repositories;
using Pricing.Domain.Models;

namespace Pricing.Infrastructure;

public class SqlitePricingDataRepository : IPricingDataRepository
{
    private readonly SqliteDatabase _database;

    public SqlitePricingDataRepository(SqliteDatabase database)
    {
        _database = database;
    }

    public TenantSettings? FindTenantSettings(TenantContext tenant)
    {
        using SqliteConnection connection = _database.OpenConnection();

        TenantSettings? settings = ReadTenantRow(connection, tenant);
        if (settings == null)
        {
            return null;
        }

        ReadVolumeTiers(connection, tenant, settings);
        return settings;
    }

    public bool UpdateTenantRates(TenantContext tenant, decimal vatRate, decimal loyaltyRate, decimal maxDiscountRate, decimal firstOrderRate)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            "UPDATE tenants SET vat_rate = $vatRate, loyalty_rate = $loyaltyRate, max_discount_rate = $maxDiscountRate, " +
            "first_order_rate = $firstOrderRate " +
            "WHERE id = $tenantId";
        command.Parameters.AddWithValue("$vatRate", DbValues.FromDecimal(vatRate));
        command.Parameters.AddWithValue("$loyaltyRate", DbValues.FromDecimal(loyaltyRate));
        command.Parameters.AddWithValue("$maxDiscountRate", DbValues.FromDecimal(maxDiscountRate));
        command.Parameters.AddWithValue("$firstOrderRate", DbValues.FromDecimal(firstOrderRate));
        command.Parameters.AddWithValue("$tenantId", tenant.TenantId);

        int changedRows = command.ExecuteNonQuery();
        return changedRows > 0;
    }

    public Client? FindClient(TenantContext tenant, string clientId)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT id, is_loyal FROM clients WHERE tenant_id = $tenantId AND id = $id";
        command.Parameters.AddWithValue("$tenantId", tenant.TenantId);
        command.Parameters.AddWithValue("$id", clientId);

        using SqliteDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        Client client = new Client();
        client.Id = reader.GetString(0);
        client.IsLoyal = reader.GetInt64(1) == 1;
        return client;
    }

    public decimal? FindHourlyRate(TenantContext tenant, string serviceCode)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT hourly_rate FROM services WHERE tenant_id = $tenantId AND code = $code";
        command.Parameters.AddWithValue("$tenantId", tenant.TenantId);
        command.Parameters.AddWithValue("$code", serviceCode);

        using SqliteDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return DbValues.ToDecimal(reader.GetString(0));
    }

    public Coupon? FindCoupon(TenantContext tenant, string code)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT code, rate, valid_until FROM coupons WHERE tenant_id = $tenantId AND code = $code";
        command.Parameters.AddWithValue("$tenantId", tenant.TenantId);
        command.Parameters.AddWithValue("$code", code);

        using SqliteDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        Coupon coupon = new Coupon();
        coupon.Code = reader.GetString(0);
        coupon.Rate = DbValues.ToDecimal(reader.GetString(1));
        coupon.ValidUntil = DbValues.ToDate(reader.GetString(2));
        return coupon;
    }

    private static TenantSettings? ReadTenantRow(SqliteConnection connection, TenantContext tenant)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT id, vat_rate, loyalty_rate, max_discount_rate, first_order_rate FROM tenants WHERE id = $tenantId";
        command.Parameters.AddWithValue("$tenantId", tenant.TenantId);

        using SqliteDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        TenantSettings settings = new TenantSettings();
        settings.TenantId = reader.GetString(0);
        settings.VatRate = DbValues.ToDecimal(reader.GetString(1));
        settings.LoyaltyRate = DbValues.ToDecimal(reader.GetString(2));
        settings.MaxDiscountRate = DbValues.ToDecimal(reader.GetString(3));
        settings.FirstOrderRate = DbValues.ToDecimal(reader.GetString(4));
        return settings;
    }

    private static void ReadVolumeTiers(SqliteConnection connection, TenantContext tenant, TenantSettings settings)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT min_hours, rate FROM volume_tiers WHERE tenant_id = $tenantId";
        command.Parameters.AddWithValue("$tenantId", tenant.TenantId);

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            VolumeTier tier = new VolumeTier();
            tier.MinHours = DbValues.ToDecimal(reader.GetString(0));
            tier.Rate = DbValues.ToDecimal(reader.GetString(1));
            settings.VolumeTiers.Add(tier);
        }
    }
}
