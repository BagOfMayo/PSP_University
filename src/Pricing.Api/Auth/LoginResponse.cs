namespace Pricing.Api.Auth;

public class LoginResponse
{
    public string AccessToken { get; set; } = "";
    public string TokenType { get; set; } = "Bearer";
    public int ExpiresInSeconds { get; set; }
    public string TenantId { get; set; } = "";
    public string Role { get; set; } = "";
}
