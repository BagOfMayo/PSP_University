using Pricing.Application.Errors;
using Pricing.Application.Models;
using Pricing.Application.Repositories;
using Pricing.Domain;
using Pricing.Domain.Models;

namespace Pricing.Application;

public class InvoiceService
{
    private readonly IPricingDataRepository _pricingData;
    private readonly IInvoiceRepository _invoices;
    private readonly PricingEngine _engine;

    public InvoiceService(IPricingDataRepository pricingData, IInvoiceRepository invoices, PricingEngine engine)
    {
        _pricingData = pricingData;
        _invoices = invoices;
        _engine = engine;
    }
    
    public PricingResult Quote(TenantContext tenant, QuoteRequest request)
    {
        PricingInput input = BuildInput(tenant, request);
        return _engine.Calculate(input);
    }
    
    public Invoice Save(TenantContext tenant, QuoteRequest request)
    {
        PricingResult result = Quote(tenant, request);

        Invoice invoice = new Invoice();
        invoice.TenantId = tenant.TenantId;
        invoice.ClientId = request.ClientId;
        invoice.InvoiceDate = request.InvoiceDate;
        invoice.Status = InvoiceStatus.Issued;
        invoice.Result = result;

        invoice.Id = _invoices.Add(tenant, invoice);
        return invoice;
    }

    public Invoice Get(TenantContext tenant, int id)
    {
        Invoice? invoice = _invoices.FindById(tenant, id);
        if (invoice == null)
        {
            throw new NotFoundException(AppErrorCodes.NotFound, "Sąskaita " + id + " nerasta.");
        }

        return invoice;
    }

    public List<Invoice> List(TenantContext tenant)
    {
        return _invoices.ListAll(tenant);
    }

    public void Void(TenantContext tenant, int id)
    {
        bool changed = _invoices.MarkVoid(tenant, id);
        if (!changed)
        {
            throw new NotFoundException(AppErrorCodes.NotFound, "Sąskaita " + id + " nerasta.");
        }
    }
    
    private PricingInput BuildInput(TenantContext tenant, QuoteRequest request)
    {
        TenantSettings? settings = _pricingData.FindTenantSettings(tenant);
        if (settings == null)
        {
            throw new NotFoundException(AppErrorCodes.TenantNotFound, "Nuomininkas " + tenant.TenantId + " nerastas.");
        }

        Client? client = _pricingData.FindClient(tenant, request.ClientId);
        if (client == null)
        {
            throw new NotFoundException(AppErrorCodes.ClientNotFound, "Užsakovas " + request.ClientId + " nerastas.");
        }

        PricingInput input = new PricingInput();
        input.Settings = settings;
        input.Client = client;
        input.InvoiceDate = request.InvoiceDate;
        input.IsFirstOrder = _invoices.CountIssuedForClient(tenant, client.Id) == 0;
        
        if (!string.IsNullOrWhiteSpace(request.PromoCode))
        {
            Coupon? coupon = _pricingData.FindCoupon(tenant, request.PromoCode);
            if (coupon == null)
            {
                throw new NotFoundException(AppErrorCodes.PromoNotFound, "Kuponas " + request.PromoCode + " nerastas.");
            }
            input.Coupon = coupon;
        }

        if (request.Lines != null)
        {
            foreach (QuoteLineRequest line in request.Lines)
            {
                decimal? hourlyRate = _pricingData.FindHourlyRate(tenant, line.ServiceCode);
                if (hourlyRate == null)
                {
                    throw new NotFoundException(AppErrorCodes.ServiceNotFound,
                        "Paslauga " + line.ServiceCode + " šio nuomininko kainoraštyje nerasta.");
                }

                PricingLine pricingLine = new PricingLine();
                pricingLine.ServiceCode = line.ServiceCode;
                pricingLine.HourlyRate = hourlyRate.Value;
                pricingLine.Minutes = line.Minutes;
                input.Lines.Add(pricingLine);
            }
        }
        
        return input;
    }
}
