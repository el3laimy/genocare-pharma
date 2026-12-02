using GenoCare.Application.Catalog;
using GenoCare.Domain.Catalog;
using GenoCare.Application.Purchasing;
using GenoCare.Domain.Inventory;
using GenoCare.Domain.Purchasing;
using Xunit;

namespace GenoCare.Application.Tests;

public sealed class CatalogUseCaseTests
{
    [Fact]
    public async Task ProductUseCaseCreatesAndUpdatesThroughStoreContract()
    {
        var store = new FakeProductStore();
        var useCases = new ProductCatalogUseCases(store);
        var created = await useCases.CreateAsync(new ProductDraft("C-1", "صنف", "وصف", 10, 6));
        Assert.NotEqual(Guid.Empty, created.Id);
        await useCases.UpdateAsync(created.Id, new ProductDraft("C-1", "صنف محدث", "وصف محفوظ", 11, 7));
        await useCases.UpdateAsync(created.Id, new ProductDraft("C-1", "صنف محدث 2", "وصف محفوظ", 12, 8));
        Assert.Equal("صنف محدث 2", store.Product!.ArabicName);
        Assert.Equal("وصف محفوظ", store.Product.Description);
        Assert.Equal(12, store.Product.CurrentRetailPrice);
    }

    [Fact]
    public async Task BatchUseCaseRejectsInvalidExpiryBeforeStoreCall()
    {
        var store = new FakeBatchStore();
        var useCases = new BatchCatalogUseCases(store);
        await Assert.ThrowsAsync<ArgumentException>(() => useCases.CreateAsync(Guid.NewGuid(), "LOT", default));
        Assert.Null(store.Batch);
    }

    [Fact]
    public async Task PurchaseReceivePostsReceiptBeforeUpdatingLine()
    {
        var writer = new FakeInventoryWriter();
        var useCases = new PurchaseUseCases(writer);
        var purchase = Purchase.Create(Guid.NewGuid(), "PO-1", [new PurchaseLine(Guid.NewGuid(), 5, 2)]);

        await useCases.ReceiveAsync(purchase, 0, Guid.NewGuid(), 3, StockCondition.Available);

        Assert.Equal(3, purchase.Lines[0].ReceivedQuantity);
        Assert.Equal("PO-1", writer.Movement!.SourceReference);
        Assert.Equal(3, writer.Movement.Quantity.Value);
    }

    [Fact]
    public async Task FailedReceiptDoesNotUpdatePurchaseLine()
    {
        var purchase = Purchase.Create(Guid.NewGuid(), "PO-FAIL", [new PurchaseLine(Guid.NewGuid(), 5, 2)]);
        var useCases = new PurchaseUseCases(new FailingInventoryWriter());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            useCases.ReceiveAsync(purchase, 0, Guid.NewGuid(), 2, StockCondition.Available));

        Assert.Equal(0, purchase.Lines[0].ReceivedQuantity);
    }

    private sealed class FakeInventoryWriter : IInventoryWriter
    {
        public StockMovement? Movement { get; private set; }
        public Task PostMovementAsync(StockMovement movement, CancellationToken cancellationToken = default)
        { Movement = movement; return Task.CompletedTask; }
    }

    private sealed class FailingInventoryWriter : IInventoryWriter
    {
        public Task PostMovementAsync(StockMovement movement, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("storage failure");
    }

    private sealed class FakeProductStore : IProductCatalogStore
    {
        public Product? Product { get; private set; }
        public Task AddAsync(Product product, CancellationToken cancellationToken = default) { Product = product; return Task.CompletedTask; }
        public Task UpdateAsync(Product product, CancellationToken cancellationToken = default) { Product = product; return Task.CompletedTask; }
        public Task<Product?> GetAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(Product?.Id == id ? Product : null);
        public Task<IReadOnlyList<Product>> SearchAsync(string query, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Product>>(Product is null ? [] : [Product]);
    }

    private sealed class FakeBatchStore : IBatchCatalogStore
    {
        public Batch? Batch { get; private set; }
        public Task AddAsync(Batch batch, CancellationToken cancellationToken = default) { Batch = batch; return Task.CompletedTask; }
        public Task<Batch?> GetAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(Batch?.Id == id ? Batch : null);
        public Task<IReadOnlyList<Batch>> ListForProductAsync(Guid productId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Batch>>(Batch is null ? [] : [Batch]);
    }
}
