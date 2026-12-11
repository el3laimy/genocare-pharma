using Microsoft.Data.Sqlite;

namespace GenoCare.Api;

public sealed class SqliteAuditStore
{
    private readonly string _connectionString;
    public SqliteAuditStore(IHostEnvironment environment)
    {
        var configured = Environment.GetEnvironmentVariable("GENOCARE_API_SQLITE");
        var path = string.IsNullOrWhiteSpace(configured) ? Path.Combine(environment.ContentRootPath, "data", "central.db") : configured;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        _connectionString = new SqliteConnectionStringBuilder { DataSource = path }.ToString();
    }

    public async Task AppendAsync(AuditEvent item, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE IF NOT EXISTS audit (event_id TEXT PRIMARY KEY, action TEXT NOT NULL, client_operation_id TEXT NOT NULL, actor TEXT NOT NULL, occurred_at TEXT NOT NULL, outcome TEXT NOT NULL); INSERT OR IGNORE INTO audit VALUES ($id,$action,$operation,$actor,$occurred,$outcome);";
        command.Parameters.AddWithValue("$id", item.EventId); command.Parameters.AddWithValue("$action", item.Action); command.Parameters.AddWithValue("$operation", item.ClientOperationId); command.Parameters.AddWithValue("$actor", item.Actor); command.Parameters.AddWithValue("$occurred", item.OccurredAt.ToString("O")); command.Parameters.AddWithValue("$outcome", item.Outcome);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
