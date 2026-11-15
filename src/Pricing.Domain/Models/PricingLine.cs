namespace Pricing.Domain.Models;

public class PricingLine
{
    public string ServiceCode { get; set; } = "";

    public decimal HourlyRate { get; set; }

    public int Minutes { get; set; }
}
