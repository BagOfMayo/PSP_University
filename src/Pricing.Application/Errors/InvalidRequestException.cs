namespace Pricing.Application.Errors;

public class InvalidRequestException : Exception
{
    public string ErrorCode { get; }

    public InvalidRequestException(string errorCode, string message) : base(message)
    {
        ErrorCode = errorCode;
    }
}
