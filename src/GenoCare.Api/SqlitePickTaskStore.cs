using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace GenoCare.Api;

public sealed class SqlitePickTaskStore
{
    private readonly string _connectionString;
    public SqlitePickTaskStore(IHostEnvironment environment)
    {
        var configured = Environment.GetEnvironmentVariable("GENOCARE_API_SQLITE");
        var path = string.IsNullOrWhiteSpace(configured) ? Path.Combine(environment.ContentRootPath, "data", "central.db") : configured;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        _connectionString = new SqliteConnectionStringBuilder { DataSource = path }.ToString();
    }

    public async Task<PickTask> PutIfAbsentAsync(PickTask task, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE IF NOT EXISTS pick_tasks (task_id TEXT PRIMARY KEY, payload TEXT NOT NULL); INSERT OR IGNORE INTO pick_tasks VALUES ($id,$payload); SELECT payload FROM pick_tasks WHERE task_id=$id;";
        command.Parameters.AddWithValue("$id", task.TaskId); command.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(task));
        var payload = (string)(await command.ExecuteScalarAsync(cancellationToken))!;
        return JsonSerializer.Deserialize<PickTask>(payload)!;
    }
}
