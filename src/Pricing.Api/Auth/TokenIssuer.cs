using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Pricing.Application.Models;

namespace Pricing.Api.Auth;

public class TokenIssuer
{
    private readonly JwtSettings _settings;

    public TokenIssuer(JwtSettings settings)
    {
        _settings = settings;
    }

    public LoginResponse Issue(UserAccount user)
    {
        List<Claim> claims = new List<Claim>();
        claims.Add(new Claim(CurrentUser.NameClaim, user.Username));
        claims.Add(new Claim(CurrentUser.TenantClaim, user.TenantId));
        claims.Add(new Claim(CurrentUser.RoleClaim, user.Role));

        SecurityTokenDescriptor descriptor = new SecurityTokenDescriptor();
        descriptor.Issuer = _settings.Issuer;
        descriptor.Audience = _settings.Audience;
        descriptor.Subject = new ClaimsIdentity(claims);
        descriptor.Expires = DateTime.UtcNow.AddMinutes(_settings.ExpiresMinutes);
        descriptor.SigningCredentials = new SigningCredentials(_settings.CreateSigningKey(), SecurityAlgorithms.HmacSha256);

        JsonWebTokenHandler handler = new JsonWebTokenHandler();

        LoginResponse response = new LoginResponse();
        response.AccessToken = handler.CreateToken(descriptor);
        response.ExpiresInSeconds = _settings.ExpiresMinutes * 60;
        response.TenantId = user.TenantId;
        response.Role = user.Role;
        return response;
    }
}
