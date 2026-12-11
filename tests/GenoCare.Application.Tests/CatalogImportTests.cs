using GenoCare.Application.Catalog;
using Xunit;

namespace GenoCare.Application.Tests;

public sealed class CatalogImportTests
{
    private sealed class FakeStore : IProductCatalogStore
    {
        public List<GenoCare.Domain.Catalog.Product> Items { get; } = [];
        public Task AddAsync(GenoCare.Domain.Catalog.Product product, CancellationToken cancellationToken = default) { Items.Add(product); return Task.CompletedTask; }
        public Task UpdateAsync(GenoCare.Domain.Catalog.Product product, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<GenoCare.Domain.Catalog.Product?> GetAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<GenoCare.Domain.Catalog.Product?>(null);
        public Task<IReadOnlyList<GenoCare.Domain.Catalog.Product>> SearchAsync(string query, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<GenoCare.Domain.Catalog.Product>>(Items);
    }

    [Fact]
    public void CsvImportIsDryRunAndReportsInvalidRows()
    {
        var result = CatalogImportUseCases.ParseCsv("InternalCode,Name,Retail,Purchase\nA-1,صنف,10,6\nA-1,مكرر,11,7\nA-2,خطأ,x,2");
        Assert.Single(result.Products); Assert.Equal(2, result.Errors.Count); Assert.Equal(3, result.Errors[0].Line); Assert.Equal(4, result.Errors[1].Line);
    }

    [Fact]
    public void ExportWritesRoundTripHeaderAndProduct()
    {
        var product = GenoCare.Domain.Catalog.Product.Create("A-1", "صنف", 10, 6);
        var csv = CatalogImportUseCases.ExportCsv([product]);
        Assert.Contains("InternalCode,Name,Retail,Purchase", csv);
        Assert.Contains("A-1,صنف,10,6", csv);
    }

    [Fact]
    public void CsvImportSupportsQuotedCommasAndEscapedQuotes()
    {
        var result = CatalogImportUseCases.ParseCsv("InternalCode,Name,Retail,Purchase\nA-1,\"صنف, كبير \"\"مميز\"\"\",10,6");
        var product = Assert.Single(result.Products);
        Assert.Empty(result.Errors);
        Assert.Equal("صنف, كبير \"مميز\"", product.ArabicName);
    }

    [Fact]
    public async Task ApplyWritesOnlyAValidImport()
    {
        var store = new FakeStore();
        await CatalogImportUseCases.ApplyAsync("InternalCode,Name,Retail,Purchase\nA-1,صنف,10,6", store);
        Assert.Single(store.Items);
        await Assert.ThrowsAsync<InvalidOperationException>(() => CatalogImportUseCases.ApplyAsync("InternalCode,Name,Retail,Purchase\nA-2,خطأ,x,6", store));
        Assert.Single(store.Items);
    }

    [Fact]
    public async Task ApplyRejectsCodesAlreadyInCatalogBeforeWriting()
    {
        var store = new FakeStore();
        store.Items.Add(GenoCare.Domain.Catalog.Product.Create("A-1", "قديم", 8, 4));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CatalogImportUseCases.ApplyAsync("InternalCode,Name,Retail,Purchase\nA-1,جديد,10,6", store));
        Assert.Single(store.Items);
        Assert.Equal("قديم", store.Items[0].ArabicName);
    }
}
