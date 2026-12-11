using System.Text.Json;

namespace GenoCare.Api;

public sealed class FileOutboxStore : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _path;
    private Dictionary<string, OutboxOperation>? _operations;

    public FileOutboxStore(IHostEnvironment environment)
    {
        var configured = Environment.GetEnvironmentVariable("GENOCARE_API_DATA");
        var directory = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(environment.ContentRootPath, "data")
            : configured;
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, "outbox.json");
    }

    public async Task<OutboxOperation> PutIfAbsentAsync(
        string clientOperationId,
        string kind,
        string payload,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var operations = await LoadAsync(cancellationToken);
            if (operations.TryGetValue(clientOperationId, out var existing))
                return existing;

            var operation = new OutboxOperation(
                clientOperationId,
                kind,
                payload,
                DateTimeOffset.UtcNow,
                "pending");
            operations[clientOperationId] = operation;
            await SaveAsync(operations, cancellationToken);
            return operation;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<OutboxOperation?> GetAsync(string clientOperationId, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var operations = await LoadAsync(cancellationToken);
            return operations.GetValueOrDefault(clientOperationId);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<Dictionary<string, OutboxOperation>> LoadAsync(CancellationToken cancellationToken)
    {
        if (_operations is not null)
            return _operations;
        if (!File.Exists(_path))
            return _operations = new Dictionary<string, OutboxOperation>(StringComparer.Ordinal);

        await using var stream = File.OpenRead(_path);
        _operations = await JsonSerializer.DeserializeAsync<Dictionary<string, OutboxOperation>>(stream, (JsonSerializerOptions?)null, cancellationToken)
            ?? new Dictionary<string, OutboxOperation>(StringComparer.Ordinal);
        return _operations;
    }

    private async Task SaveAsync(Dictionary<string, OutboxOperation> operations, CancellationToken cancellationToken)
    {
        var temporaryPath = _path + ".tmp";
        await using (var stream = File.Create(temporaryPath))
            await JsonSerializer.SerializeAsync(stream, operations, cancellationToken: cancellationToken);
        File.Move(temporaryPath, _path, true);
    }

    public void Dispose() => _gate.Dispose();
}
