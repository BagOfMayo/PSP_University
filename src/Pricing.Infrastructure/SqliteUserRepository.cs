using Microsoft.Data.Sqlite;
using Pricing.Application.Models;
using Pricing.Application.Repositories;

namespace Pricing.Infrastructure;

public class SqliteUserRepository : IUserRepository
{
    private readonly SqliteDatabase _database;

    public SqliteUserRepository(SqliteDatabase database)
    {
        _database = database;
    }

    public UserAccount? FindByUsername(string username)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT username, tenant_id, role, password_hash FROM users WHERE username = $username";
        command.Parameters.AddWithValue("$username", username);

        using SqliteDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        UserAccount user = new UserAccount();
        user.Username = reader.GetString(0);
        user.TenantId = reader.GetString(1);
        user.Role = reader.GetString(2);
        user.PasswordHash = reader.GetString(3);
        return user;
    }
}
