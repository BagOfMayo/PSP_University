namespace Pricing.Domain.Errors;

public class PricingException : Exception
{
    public string ErrorCode { get; }

    public PricingException(string errorCode, string message) : base(message)
    {
        ErrorCode = errorCode;
    }
}
