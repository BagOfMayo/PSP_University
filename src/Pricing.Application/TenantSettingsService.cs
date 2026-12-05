using Pricing.Application.Errors;
using Pricing.Application.Models;
using Pricing.Application.Repositories;
using Pricing.Domain.Models;

namespace Pricing.Application;

public class TenantSettingsService
{
    private readonly IPricingDataRepository _pricingData;

    public TenantSettingsService(IPricingDataRepository pricingData)
    {
        _pricingData = pricingData;
    }

    public TenantSettings Get(TenantContext tenant)
    {
        TenantSettings? settings = _pricingData.FindTenantSettings(tenant);
        if (settings == null)
        {
            throw new NotFoundException(AppErrorCodes.TenantNotFound, "Nuomininkas " + tenant.TenantId + " nerastas.");
        }

        return settings;
    }

    public TenantSettings UpdateRates(TenantContext tenant, TenantRatesUpdate update)
    {
        if (update.VatRate == null || update.LoyaltyRate == null || update.MaxDiscountRate == null)
        {
            throw new InvalidRequestException(AppErrorCodes.InvalidSettings, "Būtina nurodyti vatRate, loyaltyRate ir maxDiscountRate.");
        }

        CheckRate("vatRate", update.VatRate.Value);
        CheckRate("loyaltyRate", update.LoyaltyRate.Value);
        CheckRate("maxDiscountRate", update.MaxDiscountRate.Value);

        decimal firstOrderRate = Get(tenant).FirstOrderRate;
        if (update.FirstOrderRate != null)
        {
            CheckRate("firstOrderRate", update.FirstOrderRate.Value);
            firstOrderRate = update.FirstOrderRate.Value;
        }

        bool updated = _pricingData.UpdateTenantRates(tenant, update.VatRate.Value, update.LoyaltyRate.Value, update.MaxDiscountRate.Value, firstOrderRate);
        if (!updated)
        {
            throw new NotFoundException(AppErrorCodes.TenantNotFound, "Nuomininkas " + tenant.TenantId + " nerastas.");
        }

        return Get(tenant);
    }

    private static void CheckRate(string name, decimal value)
    {
        if (value < 0 || value > 1)
        {
            throw new InvalidRequestException(AppErrorCodes.InvalidSettings, name + " turi būti nuo 0 iki 1.");
        }
    }
}
