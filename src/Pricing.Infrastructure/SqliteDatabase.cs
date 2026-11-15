using Microsoft.Data.Sqlite;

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

        using SqliteCommand countCommand = connection.CreateCommand();
        countCommand.CommandText = "SELECT COUNT(*) FROM tenants";
        int tenantCount = Convert.ToInt32(countCommand.ExecuteScalar());
        if (tenantCount > 0)
        {
            return;
        }

        using SqliteCommand seedCommand = connection.CreateCommand();
        seedCommand.CommandText = SeedData.Sql;
        seedCommand.ExecuteNonQuery();
    }
}
