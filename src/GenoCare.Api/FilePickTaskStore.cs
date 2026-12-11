using System.Text.Json;

namespace GenoCare.Api;

public sealed class FilePickTaskStore : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _path;
    private Dictionary<string, PickTask>? _tasks;

    public FilePickTaskStore(IHostEnvironment environment)
    {
        var configured = Environment.GetEnvironmentVariable("GENOCARE_API_DATA");
        var directory = string.IsNullOrWhiteSpace(configured) ? Path.Combine(environment.ContentRootPath, "data") : configured;
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, "pick-tasks.json");
    }

    public async Task<PickTask> PutIfAbsentAsync(PickTask task, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var tasks = await LoadAsync(cancellationToken);
            if (tasks.TryGetValue(task.TaskId, out var existing)) return existing;
            tasks[task.TaskId] = task;
            await SaveAsync(tasks, cancellationToken);
            return task;
        }
        finally { _gate.Release(); }
    }

    public async Task<PickTask?> GetAsync(string taskId, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try { return (await LoadAsync(cancellationToken)).GetValueOrDefault(taskId); }
        finally { _gate.Release(); }
    }

    private async Task<Dictionary<string, PickTask>> LoadAsync(CancellationToken cancellationToken)
    {
        if (_tasks is not null) return _tasks;
        if (!File.Exists(_path)) return _tasks = new(StringComparer.Ordinal);
        await using var stream = File.OpenRead(_path);
        return _tasks = await JsonSerializer.DeserializeAsync<Dictionary<string, PickTask>>(stream, (JsonSerializerOptions?)null, cancellationToken) ?? new(StringComparer.Ordinal);
    }

    private async Task SaveAsync(Dictionary<string, PickTask> tasks, CancellationToken cancellationToken)
    {
        var temporaryPath = _path + ".tmp";
        await using (var stream = File.Create(temporaryPath)) await JsonSerializer.SerializeAsync(stream, tasks, cancellationToken: cancellationToken);
        File.Move(temporaryPath, _path, true);
    }

    public void Dispose() => _gate.Dispose();
}
