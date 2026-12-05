using Pricing.Application;
using Pricing.Application.Errors;
using Pricing.Application.Models;

namespace Pricing.Tests.Application;

public class AuthServiceTests : IDisposable
{
    private readonly TestDatabase _db;
    private readonly AuthService _auth;

    public AuthServiceTests()
    {
        _db = new TestDatabase();
        _auth = _db.CreateAuthService();
    }

    public void Dispose()
    {
        _db.Dispose();
    }

    // Prisijungus grąžinamas naudotojo nuomininkas ir rolė.
    [Fact]
    public void CorrectLogin_ReturnsTenantAndRole()
    {
        UserAccount user = _auth.Login("accountant-a", "AccountantA123!");

        Assert.Equal("studio-a", user.TenantId);
        Assert.Equal(Roles.Accountant, user.Role);
    }

    // Neteisingas slaptažodis - ta pati klaida, kaip ir nežinomam naudotojui.
    [Fact]
    public void WrongPassword_ThrowsInvalidCredentials()
    {
        AuthenticationFailedException? error = null;
        try
        {
            _auth.Login("admin-a", "AdminB123!");
        }
        catch (AuthenticationFailedException ex)
        {
            error = ex;
        }

        Assert.NotNull(error);
        Assert.Equal(AppErrorCodes.InvalidCredentials, error.ErrorCode);
    }

    [Fact]
    public void UnknownUser_ThrowsInvalidCredentials()
    {
        AuthenticationFailedException? error = null;
        try
        {
            _auth.Login("nera-tokio", "AdminA123!");
        }
        catch (AuthenticationFailedException ex)
        {
            error = ex;
        }

        Assert.NotNull(error);
        Assert.Equal(AppErrorCodes.InvalidCredentials, error.ErrorCode);
    }
}
