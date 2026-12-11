using GenoCare.Domain.Catalog;
using System.Globalization;
using System.Text;

namespace GenoCare.Application.Catalog;

public sealed record CatalogImportRow(string InternalCode, string ArabicName, decimal RetailPrice, decimal PurchasePrice);
public sealed record CatalogImportError(int Line, string Message);
public sealed record CatalogImportResult(IReadOnlyList<Product> Products, IReadOnlyList<CatalogImportError> Errors);

public static class CatalogImportUseCases
{
    public static async Task<CatalogImportResult> ApplyAsync(string csv, IProductCatalogStore store, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var result = ParseCsv(csv);
        var existingCodes = (await store.SearchAsync(string.Empty, cancellationToken))
            .Select(product => product.InternalCode)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingErrors = result.Products
            .Where(product => existingCodes.Contains(product.InternalCode))
            .Select(product => new CatalogImportError(0, $"Internal code already exists: {product.InternalCode}."))
            .ToList();
        if (existingErrors.Count > 0)
            result = new CatalogImportResult(result.Products.Where(product => !existingCodes.Contains(product.InternalCode)).ToList(), result.Errors.Concat(existingErrors).ToList());
        if (result.Errors.Count > 0) throw new InvalidOperationException($"Import contains {result.Errors.Count} invalid row(s).");
        foreach (var product in result.Products) await store.AddAsync(product, cancellationToken);
        return result;
    }

    public static string ExportCsv(IEnumerable<Product> products)
    {
        ArgumentNullException.ThrowIfNull(products);
        var lines = new List<string> { "InternalCode,Name,Retail,Purchase" };
        lines.AddRange(products.Select(product => string.Join(',',
            Quote(product.InternalCode), Quote(product.ArabicName),
            Quote(product.CurrentRetailPrice.ToString(CultureInfo.InvariantCulture)),
            Quote(product.CurrentPurchasePrice.ToString(CultureInfo.InvariantCulture)))));
        return string.Join(Environment.NewLine, lines);
    }

    public static CatalogImportResult ParseCsv(string csv)
    {
        ArgumentNullException.ThrowIfNull(csv);
        var products = new List<Product>(); var errors = new List<CatalogImportError>();
        var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var lines = ReadRecords(csv);
        for (var index = 0; index < lines.Count; index++)
        {
            if (index == 0 && lines[index].StartsWith("InternalCode", StringComparison.OrdinalIgnoreCase)) continue;
            var fields = ParseRecord(lines[index]);
            if (fields.Count != 4 || !decimal.TryParse(fields[2], NumberStyles.Number, CultureInfo.InvariantCulture, out var retail) || !decimal.TryParse(fields[3], NumberStyles.Number, CultureInfo.InvariantCulture, out var purchase)) { errors.Add(new(index + 1, "Expected code,name,retail price,purchase price.")); continue; }
            if (!codes.Add(fields[0].Trim())) { errors.Add(new(index + 1, "Duplicate internal code.")); continue; }
            try { products.Add(Product.Create(fields[0], fields[1], retail, purchase)); }
            catch (Exception exception) { errors.Add(new(index + 1, exception.Message)); }
        }
        return new CatalogImportResult(products, errors);
    }

    private static string Quote(string value) => value.IndexOfAny([',', '"', '\r', '\n']) >= 0
        ? $"\"{value.Replace("\"", "\"\"")}\""
        : value;

    private static List<string> ReadRecords(string csv)
    {
        var records = new List<string>();
        var current = new StringBuilder();
        var quoted = false;
        for (var index = 0; index < csv.Length; index++)
        {
            var character = csv[index];
            if (character == '"')
            {
                current.Append(character);
                if (quoted && index + 1 < csv.Length && csv[index + 1] == '"') current.Append(csv[++index]);
                else quoted = !quoted;
            }
            else if (!quoted && (character == '\n' || character == '\r'))
            {
                if (character == '\r' && index + 1 < csv.Length && csv[index + 1] == '\n') index++;
                if (current.Length > 0) records.Add(current.ToString());
                current.Clear();
            }
            else current.Append(character);
        }
        if (current.Length > 0) records.Add(current.ToString());
        return records;
    }

    private static List<string> ParseRecord(string record)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var quoted = false;
        for (var index = 0; index < record.Length; index++)
        {
            var character = record[index];
            if (character == '"')
            {
                if (quoted && index + 1 < record.Length && record[index + 1] == '"') current.Append(record[++index]);
                else quoted = !quoted;
            }
            else if (character == ',' && !quoted)
            {
                fields.Add(current.ToString().Trim());
                current.Clear();
            }
            else current.Append(character);
        }
        fields.Add(current.ToString().Trim());
        return fields;
    }
}
