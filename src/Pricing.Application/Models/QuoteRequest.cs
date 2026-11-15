namespace Pricing.Application.Models;

public class QuoteRequest
{
    public string ClientId { get; set; } = "";

    public DateOnly InvoiceDate { get; set; }
    
    public string? PromoCode { get; set; }

    public List<QuoteLineRequest> Lines { get; set; } = new List<QuoteLineRequest>();
}
