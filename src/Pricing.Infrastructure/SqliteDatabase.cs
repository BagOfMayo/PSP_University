using Microsoft.Data.Sqlite;
using Pricing.Application.Security;

namespace Pricing.Infrastructure;

public class SqliteDatabase
{
    private readonly string _connectionString;

    public SqliteDatabase(string connectionString)
    {
        _connectionString = connectionString;
    }

    public SqliteConnection OpenConnection()
    {
        SqliteConnection connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }
    
    public void EnsureCreated()
    {
        using SqliteConnection connection = OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = DatabaseSchema.CreateTables;
        command.ExecuteNonQuery();
    }
    
    public void SeedIfEmpty()
    {
        using SqliteConnection connection = OpenConnection();

        if (CountRows(connection, "tenants") == 0)
        {
            using SqliteCommand seedCommand = connection.CreateCommand();
            seedCommand.CommandText = SeedData.Sql;
            seedCommand.ExecuteNonQuery();
        }

        if (CountRows(connection, "users") == 0)
        {
            foreach (string[] user in SeedData.Users)
            {
                InsertUser(connection, user[0], user[1], user[2], user[3]);
            }
        }
    }

    private static int CountRows(SqliteConnection connection, string table)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM " + table;
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static void InsertUser(SqliteConnection connection, string username, string tenantId, string role, string password)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            "INSERT INTO users (username, tenant_id, role, password_hash) " +
            "VALUES ($username, $tenantId, $role, $passwordHash)";
        command.Parameters.AddWithValue("$username", username);
        command.Parameters.AddWithValue("$tenantId", tenantId);
        command.Parameters.AddWithValue("$role", role);
        command.Parameters.AddWithValue("$passwordHash", PasswordHasher.Hash(password));
        command.ExecuteNonQuery();
    }
}
