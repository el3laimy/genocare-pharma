using Microsoft.Data.Sqlite;

namespace GenoCare.Api;

public sealed class SqliteOutboxStore
{
    private readonly string _connectionString;
    public SqliteOutboxStore(IHostEnvironment environment)
    {
        var configured = Environment.GetEnvironmentVariable("GENOCARE_API_SQLITE");
        var path = string.IsNullOrWhiteSpace(configured) ? Path.Combine(environment.ContentRootPath, "data", "central.db") : configured;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        _connectionString = new SqliteConnectionStringBuilder { DataSource = path }.ToString();
    }

    public async Task<OutboxOperation> PutIfAbsentAsync(string id, string kind, string payload, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using (var schema = connection.CreateCommand())
        {
            schema.CommandText = "CREATE TABLE IF NOT EXISTS outbox (client_operation_id TEXT PRIMARY KEY, kind TEXT NOT NULL, payload TEXT NOT NULL, created_at TEXT NOT NULL, status TEXT NOT NULL);";
            await schema.ExecuteNonQueryAsync(cancellationToken);
        }
        await using (var insert = connection.CreateCommand())
        {
            insert.CommandText = "INSERT OR IGNORE INTO outbox VALUES ($id,$kind,$payload,$created,$status);";
            insert.Parameters.AddWithValue("$id", id); insert.Parameters.AddWithValue("$kind", kind); insert.Parameters.AddWithValue("$payload", payload);
            insert.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O")); insert.Parameters.AddWithValue("$status", "pending");
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }
        return (await GetAsync(id, cancellationToken))!;
    }

    public async Task<OutboxOperation?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT client_operation_id, kind, payload, created_at, status FROM outbox WHERE client_operation_id=$id;";
        command.Parameters.AddWithValue("$id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new OutboxOperation(reader.GetString(0), reader.GetString(1), reader.GetString(2), DateTimeOffset.Parse(reader.GetString(3), System.Globalization.CultureInfo.InvariantCulture), reader.GetString(4));
    }
}
