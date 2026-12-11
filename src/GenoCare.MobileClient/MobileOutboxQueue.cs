using System.Text.Json;

namespace GenoCare.MobileClient;

public sealed record QueuedScan(string TaskId, string ClientOperationId, MobilePickScan Scan);

public sealed class MobileOutboxStore
{
    private readonly string _path;

    public MobileOutboxStore(string dataDirectory)
    {
        Directory.CreateDirectory(dataDirectory);
        _path = Path.Combine(dataDirectory, "mobile-outbox.json");
    }

    public async Task EnqueueAsync(QueuedScan scan, CancellationToken cancellationToken = default)
    {
        var items = await ReadAsync(cancellationToken);
        if (items.All(item => item.ClientOperationId != scan.ClientOperationId)) items.Add(scan);
        await WriteAsync(items, cancellationToken);
    }

    public Task<IReadOnlyList<QueuedScan>> PendingAsync(CancellationToken cancellationToken = default) => ReadAsync(cancellationToken).ContinueWith<IReadOnlyList<QueuedScan>>(task => task.Result, cancellationToken);

    public async Task FlushAsync(GenoCareApiClient client, CancellationToken cancellationToken = default)
    {
        var items = await ReadAsync(cancellationToken);
        var remaining = new List<QueuedScan>();
        foreach (var item in items)
        {
            try { await client.SendScanAsync(item.TaskId, item.ClientOperationId, item.Scan, cancellationToken); }
            catch (HttpRequestException) { remaining.Add(item); }
        }
        await WriteAsync(remaining, cancellationToken);
    }

    private async Task<List<QueuedScan>> ReadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_path)) return [];
        await using var stream = File.OpenRead(_path);
        return await JsonSerializer.DeserializeAsync<List<QueuedScan>>(stream, (JsonSerializerOptions?)null, cancellationToken) ?? [];
    }

    private async Task WriteAsync(List<QueuedScan> items, CancellationToken cancellationToken)
    {
        var temporaryPath = _path + ".tmp";
        await using (var stream = File.Create(temporaryPath)) await JsonSerializer.SerializeAsync(stream, items, cancellationToken: cancellationToken);
        File.Move(temporaryPath, _path, true);
    }
}
