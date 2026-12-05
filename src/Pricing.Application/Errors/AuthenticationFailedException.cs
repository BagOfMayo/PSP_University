namespace Pricing.Application.Errors;

public class AuthenticationFailedException : Exception
{
    public string ErrorCode { get; }

    public AuthenticationFailedException(string errorCode, string message) : base(message)
    {
        ErrorCode = errorCode;
    }
}
