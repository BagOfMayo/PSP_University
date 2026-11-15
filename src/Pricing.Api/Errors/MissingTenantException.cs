namespace Pricing.Api.Errors;

public class MissingTenantException : Exception
{
    public const string ErrorCode = "TENANT_REQUIRED";

    public MissingTenantException(string message) : base(message)
    {
    }
}
