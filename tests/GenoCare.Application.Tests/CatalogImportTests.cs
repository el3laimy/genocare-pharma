using GenoCare.Application.Catalog;
using Xunit;

namespace GenoCare.Application.Tests;

public sealed class CatalogImportTests
{
    [Fact]
    public void CsvImportIsDryRunAndReportsInvalidRows()
    {
        var result = CatalogImportUseCases.ParseCsv("InternalCode,Name,Retail,Purchase\nA-1,صنف,10,6\nA-2,خطأ,x,2");
        Assert.Single(result.Products); Assert.Single(result.Errors); Assert.Equal(3, result.Errors[0].Line);
    }

    [Fact]
    public void ExportWritesRoundTripHeaderAndProduct()
    {
        var product = GenoCare.Domain.Catalog.Product.Create("A-1", "صنف", 10, 6);
        var csv = CatalogImportUseCases.ExportCsv([product]);
        Assert.Contains("InternalCode,Name,Retail,Purchase", csv);
        Assert.Contains("A-1,صنف,10,6", csv);
    }
}
