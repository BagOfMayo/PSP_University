using Pricing.Domain.Models;

namespace Pricing.Application.Models;

public class Invoice
{
    public int Id { get; set; }

    public string TenantId { get; set; } = "";

    public string ClientId { get; set; } = "";

    public DateOnly InvoiceDate { get; set; }

    public string Status { get; set; } = InvoiceStatus.Issued;

    public PricingResult Result { get; set; } = new PricingResult();
}
