using Pricing.Application.Models;

namespace Pricing.Application.Repositories;

public interface IInvoiceRepository
{
    int Add(TenantContext tenant, Invoice invoice);
    
    Invoice? FindById(TenantContext tenant, int id);

    List<Invoice> ListAll(TenantContext tenant);
    
    bool MarkVoid(TenantContext tenant, int id);

    int CountIssuedForClient(TenantContext tenant, string clientId);
}
