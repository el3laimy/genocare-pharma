using GenoCare.Domain.Purchasing;
using GenoCare.Domain.Inventory;
using GenoCare.Application.Purchasing;
using Microsoft.EntityFrameworkCore;

namespace GenoCare.Infrastructure.Persistence;

public sealed class PurchasePersistence(IDbContextFactory<GenoCareDbContext> contextFactory, InventoryPersistence? inventory = null) : IPurchaseReceivingStore
{
    public sealed record SupplierBalanceRow(Guid SupplierId, string SupplierName, decimal Balance);

    public async Task AddAsync(Purchase purchase, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(purchase);
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        db.Purchases.Add(new PurchaseRecord { Id = purchase.Id, SupplierId = purchase.SupplierId, Reference = purchase.Reference, Status = purchase.Status, CreatedAt = DateTimeOffset.UtcNow });
        db.PurchaseLines.AddRange(purchase.Lines.Select(line => new PurchaseLineRecord
        {
            Id = Guid.NewGuid(), PurchaseId = purchase.Id, ProductId = line.ProductId,
            OrderedQuantity = line.OrderedQuantity, ReceivedQuantity = line.ReceivedQuantity, UnitCost = line.UnitCost
        }));
        await SqliteRetryPolicy.SaveChangesAsync(db, cancellationToken);
    }

    public async Task RecordSupplierDebtAsync(Guid purchaseId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var purchase = await db.Purchases.SingleOrDefaultAsync(x => x.Id == purchaseId, cancellationToken)
            ?? throw new InvalidOperationException("The purchase does not exist.");
        if (await db.SupplierLedgerEntries.AnyAsync(x => x.PurchaseId == purchaseId, cancellationToken))
            return;
        var amount = await db.PurchaseLines.Where(x => x.PurchaseId == purchaseId)
            .SumAsync(x => x.UnitCost * x.OrderedQuantity, cancellationToken);
        db.SupplierLedgerEntries.Add(new SupplierLedgerEntryRecord
        {
            SupplierId = purchase.SupplierId, PurchaseId = purchaseId, Amount = amount, OccurredAt = DateTimeOffset.UtcNow
        });
        await SqliteRetryPolicy.SaveChangesAsync(db, cancellationToken);
    }

    public async Task ReceiveAndPostInventoryAsync(Guid purchaseId, Guid lineId, Guid batchId, int quantity,
        StockCondition condition = StockCondition.Available, CancellationToken cancellationToken = default)
    {
        if (inventory is null) throw new InvalidOperationException("Inventory persistence is not configured.");
        var line = await GetLineAsync(purchaseId, lineId, cancellationToken)
            ?? throw new InvalidOperationException("The purchase line does not exist.");
        await inventory.PostMovementAsync(new StockReceipt(line.ProductId, batchId, BoxQuantity.Positive(quantity), condition,
            $"PURCHASE:{purchaseId}", DateTimeOffset.UtcNow), cancellationToken);
        await ReceiveAsync(purchaseId, lineId, quantity, cancellationToken);
    }

    private async Task<PurchaseLineRecord?> GetLineAsync(Guid purchaseId, Guid lineId, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.PurchaseLines.AsNoTracking().SingleOrDefaultAsync(x => x.PurchaseId == purchaseId && x.Id == lineId, cancellationToken);
    }

    public async Task<PurchaseRecord?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Purchases.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<PurchaseRecord>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Purchases.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SupplierBalanceRow>> ListSupplierBalancesAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var suppliers = await db.Parties.AsNoTracking().Where(x => x.Kind == GenoCare.Domain.Parties.PartyKind.Supplier)
            .OrderBy(x => x.Name).ToListAsync(cancellationToken);
        var result = new List<SupplierBalanceRow>(suppliers.Count);
        foreach (var supplier in suppliers)
        {
            var ledger = await db.SupplierLedgerEntries.Where(x => x.SupplierId == supplier.Id).SumAsync(x => x.Amount, cancellationToken);
            result.Add(new SupplierBalanceRow(supplier.Id, supplier.Name, supplier.OpeningBalance + ledger));
        }
        return result;
    }

    public async Task<IReadOnlyList<PurchaseLineRecord>> ListLinesAsync(Guid purchaseId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.PurchaseLines.AsNoTracking().Where(x => x.PurchaseId == purchaseId).OrderBy(x => x.Id).ToListAsync(cancellationToken);
    }

    public async Task<PurchaseStatus> ReceiveAsync(Guid purchaseId, Guid lineId, int quantity,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var line = await db.PurchaseLines.SingleOrDefaultAsync(
            x => x.Id == lineId && x.PurchaseId == purchaseId, cancellationToken)
            ?? throw new InvalidOperationException("The purchase line does not exist.");
        ArgumentOutOfRangeException.ThrowIfGreaterThan(quantity, line.OrderedQuantity - line.ReceivedQuantity);
        line.ReceivedQuantity += quantity;
        var lines = await db.PurchaseLines.Where(x => x.PurchaseId == purchaseId).ToListAsync(cancellationToken);
        var status = lines.All(x => x.ReceivedQuantity == 0)
            ? PurchaseStatus.Draft
            : lines.All(x => x.ReceivedQuantity == x.OrderedQuantity)
                ? PurchaseStatus.Received
                : PurchaseStatus.PartiallyReceived;
        var purchase = await db.Purchases.SingleAsync(x => x.Id == purchaseId, cancellationToken);
        purchase.Status = status;
        await SqliteRetryPolicy.SaveChangesAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return status;
    }

    async Task<PurchaseStatus> IPurchaseReceivingStore.ReceiveAsync(Guid purchaseId, int lineIndex, int quantity, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var lineId = await db.PurchaseLines.Where(x => x.PurchaseId == purchaseId)
            .OrderBy(x => x.Id).Select(x => (Guid?)x.Id).Skip(lineIndex).FirstOrDefaultAsync(cancellationToken);
        if (lineId is null) throw new ArgumentOutOfRangeException(nameof(lineIndex));
        return await ReceiveAsync(purchaseId, lineId.Value, quantity, cancellationToken);
    }
}
