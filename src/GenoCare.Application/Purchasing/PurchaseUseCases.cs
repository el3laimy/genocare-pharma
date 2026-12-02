using GenoCare.Application.Catalog;
using GenoCare.Domain.Inventory;
using GenoCare.Domain.Purchasing;

namespace GenoCare.Application.Purchasing;

public interface IPurchaseReceivingStore
{
    Task<PurchaseStatus> ReceiveAsync(Guid purchaseId, int lineIndex, int quantity, CancellationToken cancellationToken = default);
    Task RecordSupplierDebtAsync(Guid purchaseId, CancellationToken cancellationToken = default);
}

public sealed class PurchaseUseCases(IInventoryWriter inventory, IPurchaseReceivingStore? receivingStore = null)
{
    public async Task ReceiveAsync(Purchase purchase, int lineIndex, Guid batchId, int quantity,
        StockCondition condition, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(purchase);
        if (lineIndex < 0 || lineIndex >= purchase.Lines.Count) throw new ArgumentOutOfRangeException(nameof(lineIndex));
        var line = purchase.Lines[lineIndex];
        if (quantity <= 0 || quantity > line.RemainingQuantity) throw new ArgumentOutOfRangeException(nameof(quantity));
        var movement = new StockReceipt(line.ProductId, batchId, BoxQuantity.Positive(quantity), condition,
            purchase.Reference, DateTimeOffset.UtcNow);
        await inventory.PostMovementAsync(movement, cancellationToken);
        line.Receive(quantity);
        if (receivingStore is not null)
        {
            await receivingStore.ReceiveAsync(purchase.Id, lineIndex, quantity, cancellationToken);
            if (purchase.Status == PurchaseStatus.Received)
                await receivingStore.RecordSupplierDebtAsync(purchase.Id, cancellationToken);
        }
    }
}
