namespace Pricing.Infrastructure;

public static class DatabaseSchema
{
    public const string CreateTables = @"
CREATE TABLE IF NOT EXISTS tenants (
    id                TEXT PRIMARY KEY,
    name              TEXT NOT NULL,
    vat_rate          TEXT NOT NULL,
    loyalty_rate      TEXT NOT NULL,
    max_discount_rate TEXT NOT NULL,
    first_order_rate  TEXT NOT NULL DEFAULT '0'
);

CREATE TABLE IF NOT EXISTS volume_tiers (
    tenant_id TEXT NOT NULL REFERENCES tenants(id),
    min_hours TEXT NOT NULL,
    rate      TEXT NOT NULL,
    PRIMARY KEY (tenant_id, min_hours)
);

CREATE TABLE IF NOT EXISTS services (
    tenant_id   TEXT NOT NULL REFERENCES tenants(id),
    code        TEXT NOT NULL,
    name        TEXT NOT NULL,
    hourly_rate TEXT NOT NULL,
    PRIMARY KEY (tenant_id, code)
);

CREATE TABLE IF NOT EXISTS clients (
    tenant_id TEXT NOT NULL REFERENCES tenants(id),
    id        TEXT NOT NULL,
    name      TEXT NOT NULL,
    is_loyal  INTEGER NOT NULL,
    PRIMARY KEY (tenant_id, id)
);

CREATE TABLE IF NOT EXISTS coupons (
    tenant_id   TEXT NOT NULL REFERENCES tenants(id),
    code        TEXT NOT NULL,
    rate        TEXT NOT NULL,
    valid_until TEXT NOT NULL,
    PRIMARY KEY (tenant_id, code)
);

CREATE TABLE IF NOT EXISTS invoices (
    id           INTEGER PRIMARY KEY AUTOINCREMENT,
    tenant_id    TEXT NOT NULL REFERENCES tenants(id),
    client_id    TEXT NOT NULL,
    invoice_date TEXT NOT NULL,
    status       TEXT NOT NULL,
    total        TEXT NOT NULL,
    result_json  TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS users (
    username      TEXT PRIMARY KEY,
    tenant_id     TEXT NOT NULL REFERENCES tenants(id),
    role          TEXT NOT NULL,
    password_hash TEXT NOT NULL
);
";
}
