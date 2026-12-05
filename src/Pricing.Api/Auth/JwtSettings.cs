using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Pricing.Api.Auth;

public class JwtSettings
{
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public string Key { get; set; } = "";
    public int ExpiresMinutes { get; set; }

    public static JwtSettings FromConfiguration(IConfiguration configuration)
    {
        JwtSettings settings = new JwtSettings();
        settings.Issuer = configuration["Jwt:Issuer"] ?? "pricing-api";
        settings.Audience = configuration["Jwt:Audience"] ?? "pricing-api";
        settings.Key = configuration["Jwt:Key"] ?? "";
        settings.ExpiresMinutes = int.Parse(configuration["Jwt:ExpiresMinutes"] ?? "480");

        if (settings.Key.Length < 32)
        {
            throw new InvalidOperationException("Jwt:Key turi būti bent 32 simbolių (aplinkos kintamasis Jwt__Key).");
        }

        return settings;
    }

    public SymmetricSecurityKey CreateSigningKey()
    {
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key));
    }

    public TokenValidationParameters CreateValidationParameters()
    {
        TokenValidationParameters parameters = new TokenValidationParameters();
        parameters.ValidateIssuer = true;
        parameters.ValidIssuer = Issuer;
        parameters.ValidateAudience = true;
        parameters.ValidAudience = Audience;
        parameters.ValidateIssuerSigningKey = true;
        parameters.IssuerSigningKey = CreateSigningKey();
        parameters.ValidateLifetime = true;
        parameters.NameClaimType = CurrentUser.NameClaim;
        parameters.RoleClaimType = CurrentUser.RoleClaim;
        return parameters;
    }
}
