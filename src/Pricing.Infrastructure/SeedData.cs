namespace Pricing.Infrastructure;

public static class SeedData
{
    public const string Sql = @"
INSERT INTO tenants (id, name, vat_rate, loyalty_rate, max_discount_rate) VALUES
    ('studio-a', 'Studio A', '0.21', '0.05', '0.20'),
    ('studio-b', 'Studio B', '0',    '0',    '0.15');

INSERT INTO volume_tiers (tenant_id, min_hours, rate) VALUES
    ('studio-a', '10', '0.05'),
    ('studio-a', '20', '0.10'),
    ('studio-b', '15', '0.08');

INSERT INTO services (tenant_id, code, name, hourly_rate) VALUES
    ('studio-a', 'DEV',    'Programavimas', '50'),
    ('studio-a', 'CONS',   'Konsultacija',  '70'),
    ('studio-b', 'DESIGN', 'Dizainas',      '40'),
    ('studio-b', 'ILLUS',  'Iliustracija',  '35');

INSERT INTO clients (tenant_id, id, name, is_loyal) VALUES
    ('studio-a', 'client-a-01', 'UAB Pavyzdys', 0),
    ('studio-a', 'client-a-02', 'UAB Lojalus',  1),
    ('studio-b', 'client-b-01', 'MB Kūryba',    0);

INSERT INTO coupons (tenant_id, code, rate, valid_until) VALUES
    ('studio-a', 'SPRING10',  '0.10', '2026-12-31'),
    ('studio-a', 'WELCOME15', '0.15', '2027-06-30');
";

    public static readonly string[][] Users =
    {
        new[] { "admin-a",      "studio-a", "ADMIN",      "AdminA123!" },
        new[] { "accountant-a", "studio-a", "ACCOUNTANT", "AccountantA123!" },
        new[] { "admin-b",      "studio-b", "ADMIN",      "AdminB123!" },
        new[] { "accountant-b", "studio-b", "ACCOUNTANT", "AccountantB123!" }
    };
}
