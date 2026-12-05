using Pricing.Domain.Models;

namespace Pricing.Application.Repositories;

public interface IPricingDataRepository
{
    TenantSettings? FindTenantSettings(TenantContext tenant);

    Client? FindClient(TenantContext tenant, string clientId);

    decimal? FindHourlyRate(TenantContext tenant, string serviceCode);

    Coupon? FindCoupon(TenantContext tenant, string code);

    bool UpdateTenantRates(TenantContext tenant, decimal vatRate, decimal loyaltyRate, decimal maxDiscountRate, decimal firstOrderRate);
}
