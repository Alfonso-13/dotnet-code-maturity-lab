using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DotnetCodeMaturityLab.Features.Orders;

public static class OrderDatabaseInitializer
{
    private const string InitialMigrationId = "20261126004205_InitialOrdersSchema";

    public static async Task InitializeAsync(
        IDbContextFactory<OrderDbContext> contextFactory,
        CancellationToken cancellationToken = default)
    {
        await using var database = await contextFactory.CreateDbContextAsync(cancellationToken);
        var connectionString = database.Database.GetDbConnection().ConnectionString;
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        if (await TableExistsAsync(connection, "Orders", cancellationToken)
            && !await TableExistsAsync(connection, "__EFMigrationsHistory", cancellationToken))
        {
            await BaselineExistingOrdersAsync(connection, cancellationToken);
        }

        await database.Database.MigrateAsync(cancellationToken);
    }

    private static async Task BaselineExistingOrdersAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken)
    {
        var expected = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Id"] = "TEXT",
            ["ProductCode"] = "TEXT",
            ["Quantity"] = "INTEGER",
            ["UnitPrice"] = "TEXT",
            ["Subtotal"] = "TEXT",
            ["Status"] = "TEXT"
        };
        await using var schema = connection.CreateCommand();
        schema.CommandText = "PRAGMA table_info('Orders')";
        await using (var reader = await schema.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                var name = reader.GetString(1);
                var type = reader.GetString(2);
                if (!expected.Remove(name, out var expectedType)
                    || !string.Equals(type, expectedType, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        "The existing Orders schema does not match the initial migration. No database changes were made.");
                }
            }
        }

        if (expected.Count != 0)
            throw new InvalidOperationException(
                "The existing Orders schema is incomplete. No database changes were made.");

        // Keep a one-time SQLite backup before registering the migration baseline.
        // The baseline only records the already existing table; EF must never recreate its rows.
        var dataSource = new SqliteConnectionStringBuilder(connection.ConnectionString).DataSource;
        if (dataSource is ":memory:" or "" || dataSource.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Legacy SQLite migration requires a file-backed database.");

        var backupPath = dataSource + ".pre-migrations.bak";
        if (!File.Exists(backupPath))
        {
            await using var backup = new SqliteConnection(
                new SqliteConnectionStringBuilder { DataSource = backupPath, Pooling = false }.ConnectionString);
            await backup.OpenAsync(cancellationToken);
            connection.BackupDatabase(backup);
        }

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var baseline = connection.CreateCommand();
        baseline.Transaction = (SqliteTransaction)transaction;
        baseline.CommandText = """
            CREATE TABLE "__EFMigrationsHistory" (
                "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
                "ProductVersion" TEXT NOT NULL
            );
            INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
            VALUES ($migrationId, $productVersion);
            """;
        baseline.Parameters.AddWithValue("$migrationId", InitialMigrationId);
        baseline.Parameters.AddWithValue("$productVersion", "10.0.15");
        await baseline.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task<bool> TableExistsAsync(
        SqliteConnection connection,
        string table,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1 FROM sqlite_master WHERE type = 'table' AND name = $name LIMIT 1";
        command.Parameters.AddWithValue("$name", table);
        return await command.ExecuteScalarAsync(cancellationToken) is not null;
    }
}
