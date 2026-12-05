using Pricing.Application.Models;

namespace Pricing.Application.Repositories;

public interface IUserRepository
{
    UserAccount? FindByUsername(string username);
}
