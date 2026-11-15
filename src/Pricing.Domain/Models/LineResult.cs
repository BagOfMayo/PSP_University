namespace Pricing.Domain.Models;

public class LineResult
{
    public string ServiceCode { get; set; } = "";
    
    public int Minutes { get; set; }
    
    public int BilledMinutes { get; set; }

    public decimal HourlyRate { get; set; }

    public decimal Amount { get; set; }
}
