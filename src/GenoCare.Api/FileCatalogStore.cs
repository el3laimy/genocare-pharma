using System.Text.Json;

namespace GenoCare.Api;

public sealed class FileCatalogStore
{
    private readonly string _path;
    public FileCatalogStore(IHostEnvironment environment)
    {
        var configured = Environment.GetEnvironmentVariable("GENOCARE_API_DATA");
        var directory = string.IsNullOrWhiteSpace(configured) ? Path.Combine(environment.ContentRootPath, "data") : configured;
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, "catalog.json");
    }

    public async Task<IReadOnlyList<CatalogProduct>> ListAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_path)) return [];
        await using var stream = File.OpenRead(_path);
        return await JsonSerializer.DeserializeAsync<List<CatalogProduct>>(stream, (JsonSerializerOptions?)null, cancellationToken) ?? [];
    }
}
