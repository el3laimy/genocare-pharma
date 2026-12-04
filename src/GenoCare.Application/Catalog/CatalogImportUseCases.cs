using GenoCare.Domain.Catalog;

namespace GenoCare.Application.Catalog;

public sealed record CatalogImportRow(string InternalCode, string ArabicName, decimal RetailPrice, decimal PurchasePrice);
public sealed record CatalogImportError(int Line, string Message);
public sealed record CatalogImportResult(IReadOnlyList<Product> Products, IReadOnlyList<CatalogImportError> Errors);

public static class CatalogImportUseCases
{
    public static CatalogImportResult ParseCsv(string csv)
    {
        ArgumentNullException.ThrowIfNull(csv);
        var products = new List<Product>(); var errors = new List<CatalogImportError>();
        var lines = csv.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
        for (var index = 0; index < lines.Length; index++)
        {
            if (index == 0 && lines[index].StartsWith("InternalCode", StringComparison.OrdinalIgnoreCase)) continue;
            var fields = lines[index].Split(',');
            if (fields.Length != 4 || !decimal.TryParse(fields[2], out var retail) || !decimal.TryParse(fields[3], out var purchase)) { errors.Add(new(index + 1, "Expected code,name,retail price,purchase price.")); continue; }
            try { products.Add(Product.Create(fields[0], fields[1], retail, purchase)); }
            catch (Exception exception) { errors.Add(new(index + 1, exception.Message)); }
        }
        return new CatalogImportResult(products, errors);
    }
}
