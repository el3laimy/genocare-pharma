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

    public async Task<IReadOnlyList<PickTask>> ListAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try { return (await LoadAsync(cancellationToken)).Values.OrderBy(task => task.TaskId).ToArray(); }
        finally { _gate.Release(); }
    }

    public async Task<PickTask?> ApplyScanAsync(string taskId, PickScanEvent scan, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var tasks = await LoadAsync(cancellationToken);
            if (!tasks.TryGetValue(taskId, out var task)) return null;
            var index = task.Lines.ToList().FindIndex(line => line.ProductId == scan.ProductId);
            if (index < 0) return task;
            var line = task.Lines[index];
            var picked = line.PickedQuantity + scan.Quantity;
            if (picked > line.RequestedQuantity) throw new InvalidOperationException("Picked quantity exceeds requested quantity.");
            var status = picked == line.RequestedQuantity ? "Picked" : "Partial";
            var lines = task.Lines.ToList();
            lines[index] = line with { PickedQuantity = picked, Status = status };
            var updated = task with { Lines = lines, Status = lines.All(item => item.PickedQuantity == item.RequestedQuantity) ? "Picked" : "Picking" };
            tasks[taskId] = updated;
            await SaveAsync(tasks, cancellationToken);
            return updated;
        }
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
