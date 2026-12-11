using Microsoft.Data.Sqlite;

namespace GenoCare.Api;

public sealed class SqliteCatalogStore
{
    private readonly string _connectionString;

    public SqliteCatalogStore(IHostEnvironment environment)
    {
        var configured = Environment.GetEnvironmentVariable("GENOCARE_API_SQLITE");
        var path = string.IsNullOrWhiteSpace(configured) ? Path.Combine(environment.ContentRootPath, "data", "central.db") : configured;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        _connectionString = new SqliteConnectionStringBuilder { DataSource = path }.ToString();
    }

    public async Task<IReadOnlyList<CatalogProduct>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var schema = connection.CreateCommand();
        schema.CommandText = "CREATE TABLE IF NOT EXISTS products (product_id TEXT PRIMARY KEY, code TEXT NOT NULL, name TEXT NOT NULL, available_quantity INTEGER NOT NULL);";
        await schema.ExecuteNonQueryAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT product_id, code, name, available_quantity FROM products ORDER BY product_id;";
        var products = new List<CatalogProduct>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            products.Add(new CatalogProduct(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetInt32(3)));
        return products;
    }
}
