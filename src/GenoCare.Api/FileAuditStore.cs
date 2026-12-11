using System.Text.Json;

namespace GenoCare.Api;

public sealed class FileAuditStore : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _path;
    private List<AuditEvent>? _events;

    public FileAuditStore(IHostEnvironment environment)
    {
        var configured = Environment.GetEnvironmentVariable("GENOCARE_API_DATA");
        var directory = string.IsNullOrWhiteSpace(configured) ? Path.Combine(environment.ContentRootPath, "data") : configured;
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, "audit.json");
    }

    public async Task AppendAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var events = await LoadAsync(cancellationToken);
            events.Add(auditEvent);
            var temporaryPath = _path + ".tmp";
            await using (var stream = File.Create(temporaryPath))
                await JsonSerializer.SerializeAsync(stream, events, cancellationToken: cancellationToken);
            File.Move(temporaryPath, _path, true);
        }
        finally { _gate.Release(); }
    }

    public async Task<IReadOnlyList<AuditEvent>> ListAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try { return (await LoadAsync(cancellationToken)).ToArray(); }
        finally { _gate.Release(); }
    }

    private async Task<List<AuditEvent>> LoadAsync(CancellationToken cancellationToken)
    {
        if (_events is not null) return _events;
        if (!File.Exists(_path)) return _events = new List<AuditEvent>();
        await using var stream = File.OpenRead(_path);
        return _events = await JsonSerializer.DeserializeAsync<List<AuditEvent>>(stream, (JsonSerializerOptions?)null, cancellationToken) ?? new List<AuditEvent>();
    }

    public void Dispose() => _gate.Dispose();
}
