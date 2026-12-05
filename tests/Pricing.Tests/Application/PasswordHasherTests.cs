using Pricing.Application.Security;

namespace Pricing.Tests.Application;

public class PasswordHasherTests
{
    // Teisingas slaptažodis tinka, o maiša nesaugo paties slaptažodžio.
    [Fact]
    public void CorrectPassword_IsVerified()
    {
        string hash = PasswordHasher.Hash("Slaptas123!");

        Assert.DoesNotContain("Slaptas123!", hash);
        Assert.True(PasswordHasher.Verify("Slaptas123!", hash));
    }

    // Neteisingas slaptažodis atmetamas.
    [Fact]
    public void WrongPassword_IsRejected()
    {
        string hash = PasswordHasher.Hash("Slaptas123!");

        Assert.False(PasswordHasher.Verify("slaptas123!", hash));
    }
}
