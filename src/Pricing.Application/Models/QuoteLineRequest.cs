namespace Pricing.Application.Models;

public class QuoteLineRequest
{
    public string ServiceCode { get; set; } = "";

    public int Minutes { get; set; }
}
