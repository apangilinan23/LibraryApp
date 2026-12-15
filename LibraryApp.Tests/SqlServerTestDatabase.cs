using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using LibraryApp.Service.Data;

namespace LibraryApp.Tests;

internal sealed class SqlServerTestDatabase : IAsyncDisposable
{
    private readonly string databaseName;
    private readonly SqlConnectionStringBuilder target;

    private SqlServerTestDatabase(string databaseName, SqlConnectionStringBuilder target)
    {
        this.databaseName = databaseName;
        this.target = target;
    }

    public string ConnectionString => target.ConnectionString;

    public static async Task<SqlServerTestDatabase> CreateAsync()
    {
        var server = Environment.GetEnvironmentVariable("LIBRARYAPP_TEST_SQLSERVER")
            ?? "Server=.\\SQLEXPRESS;Trusted_Connection=True;TrustServerCertificate=True";
        var master = new SqlConnectionStringBuilder(server) { InitialCatalog = "master", ConnectTimeout = 30 };
        var name = $"LibraryApp_Test_{Guid.NewGuid():N}";

        await using var connection = new SqlConnection(master.ConnectionString);
        try
        {
            await connection.OpenAsync();
        }
        catch (SqlException exception)
        {
            throw new InvalidOperationException(
                $"SQL Server test infrastructure is unavailable. Set LIBRARYAPP_TEST_SQLSERVER to a reachable server (connection attempt: {master.DataSource}).", exception);
        }

        await using (var collision = connection.CreateCommand())
        {
            collision.CommandText = "SELECT COUNT(*) FROM sys.databases WHERE name = @name;";
            collision.Parameters.AddWithValue("@name", name);
            var count = Convert.ToInt32(await collision.ExecuteScalarAsync());
            if (count != 0)
                throw new InvalidOperationException($"Refusing to reuse or replace database '{name}'.");
        }

        await using (var create = connection.CreateCommand())
        {
            create.CommandText = $"CREATE DATABASE [{name.Replace("]", "]]")}]";
            await create.ExecuteNonQueryAsync();
        }

        var target = new SqlConnectionStringBuilder(server) { InitialCatalog = name, ConnectTimeout = 30 };
        var database = new SqlServerTestDatabase(name, target);
        try
        {
            var options = new DbContextOptionsBuilder<LibraryDbContext>().UseSqlServer(target.ConnectionString).Options;
            await using var db = new LibraryDbContext(options);
            await db.Database.MigrateAsync();
            return database;
        }
        catch (SqlException exception)
        {
            await database.DisposeAsync();
            throw new InvalidOperationException($"Failed to migrate isolated SQL Server test database '{name}'.", exception);
        }
        catch (InvalidOperationException exception)
        {
            await database.DisposeAsync();
            throw new InvalidOperationException($"Failed to migrate isolated SQL Server test database '{name}'.", exception);
        }
    }

    public async ValueTask DisposeAsync()
    {
        var master = new SqlConnectionStringBuilder(target.ConnectionString) { InitialCatalog = "master" };
        await using var connection = new SqlConnection(master.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"ALTER DATABASE [{databaseName.Replace("]", "]]")}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{databaseName.Replace("]", "]]")}]";
        await command.ExecuteNonQueryAsync();
    }
}
