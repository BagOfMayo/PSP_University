namespace Pricing.Application.Models;

public class UserAccount
{
    public string Username { get; set; } = "";
    public string TenantId { get; set; } = "";
    public string Role { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}
