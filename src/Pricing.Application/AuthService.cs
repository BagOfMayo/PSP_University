using Pricing.Application.Errors;
using Pricing.Application.Models;
using Pricing.Application.Repositories;
using Pricing.Application.Security;

namespace Pricing.Application;

public class AuthService
{
    private readonly IUserRepository _users;

    public AuthService(IUserRepository users)
    {
        _users = users;
    }

    public UserAccount Login(string username, string password)
    {
        UserAccount? user = null;
        if (!string.IsNullOrWhiteSpace(username))
        {
            user = _users.FindByUsername(username.Trim());
        }

        if (user == null || !PasswordHasher.Verify(password, user.PasswordHash))
        {
            throw new AuthenticationFailedException(AppErrorCodes.InvalidCredentials, "Neteisingas naudotojo vardas arba slaptažodis.");
        }

        return user;
    }
}
