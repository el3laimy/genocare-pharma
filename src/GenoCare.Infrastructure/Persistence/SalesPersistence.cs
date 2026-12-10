using GenoCare.Domain.Sales;
using GenoCare.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace GenoCare.Infrastructure.Persistence;

public sealed class SalesPersistence(IDbContextFactory<GenoCareDbContext> contextFactory, InventoryPersistence? inventory = null, AuditPersistence? audit = null)
{
    public sealed record SalesReportRow(Guid SalesId, string Reference, DateTimeOffset CreatedAt, int Quantity, decimal Total);

    public async Task AddAsync(SalesOrder order, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        db.Sales.Add(new SalesRecord { Id = order.Id, CustomerId = order.CustomerId, Reference = order.Reference, Status = order.Status, CreatedAt = DateTimeOffset.UtcNow });
        db.SalesLines.AddRange(order.Lines.Select(line => new SalesLineRecord { Id = Guid.NewGuid(), SalesId = order.Id, ProductId = line.ProductId, Quantity = line.Quantity, UnitPrice = line.UnitPrice, Discount = line.Discount, BonusQuantity = line.BonusQuantity }));
        await SqliteRetryPolicy.SaveChangesAsync(db, cancellationToken);
        if (audit is not null) await audit.AppendAsync(new AuditEntryRecord { Actor = "desktop", Action = "create", EntityType = "Sales", EntityId = order.Id.ToString(), AfterJson = $"{{\"reference\":\"{order.Reference}\",\"total\":{order.Total.ToString(System.Globalization.CultureInfo.InvariantCulture)}}}", OccurredAt = DateTimeOffset.UtcNow }, cancellationToken);
    }
    public async Task<IReadOnlyList<SalesRecord>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Sales.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SalesLineRecord>> ListLinesAsync(Guid salesId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.SalesLines.AsNoTracking().Where(x => x.SalesId == salesId).OrderBy(x => x.Id).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SalesReportRow>> ListPostedReportAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var sales = (await db.Sales.AsNoTracking().Where(x => x.Status == SalesDocumentStatus.Posted)
            .ToListAsync(cancellationToken)).OrderByDescending(x => x.CreatedAt).ToList();
        var result = new List<SalesReportRow>(sales.Count);
        foreach (var sale in sales)
        {
            var lines = await db.SalesLines.AsNoTracking().Where(x => x.SalesId == sale.Id).ToListAsync(cancellationToken);
            result.Add(new SalesReportRow(sale.Id, sale.Reference, sale.CreatedAt,
                lines.Sum(x => x.Quantity), lines.Sum(x => (x.UnitPrice - x.Discount) * x.Quantity)));
        }
        return result;
    }

    public async Task PostAsync(Guid salesId, Guid lineId, Guid batchId, int quantity, CancellationToken cancellationToken = default)
    {
        if (inventory is null) throw new InvalidOperationException("Inventory persistence is not configured.");
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var sale = await db.Sales.SingleOrDefaultAsync(x => x.Id == salesId, cancellationToken) ?? throw new InvalidOperationException("Sale does not exist.");
        if (sale.Status != SalesDocumentStatus.Draft) throw new InvalidOperationException("Only drafts can be posted.");
        var line = await db.SalesLines.SingleOrDefaultAsync(x => x.Id == lineId && x.SalesId == salesId, cancellationToken) ?? throw new InvalidOperationException("Sales line does not exist.");
        if (quantity <= 0 || quantity > line.Quantity) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (await db.SalesAllocations.AnyAsync(x => x.SalesLineId == lineId, cancellationToken)) throw new InvalidOperationException("Sales line is already allocated.");
        var stockQuantity = checked(quantity + line.BonusQuantity);
        await inventory.PostMovementAsync(new StockIssue(line.ProductId, batchId, BoxQuantity.Positive(stockQuantity), StockCondition.Available, $"SALE:{salesId}", DateTimeOffset.UtcNow), cancellationToken);
        db.SalesAllocations.Add(new SalesAllocationRecord { Id = Guid.NewGuid(), SalesLineId = lineId, BatchId = batchId, Quantity = stockQuantity });
        sale.Status = SalesDocumentStatus.Posted;
        await SqliteRetryPolicy.SaveChangesAsync(db, cancellationToken);
        if (audit is not null) await audit.AppendAsync(new AuditEntryRecord { Actor = "desktop", Action = "post", EntityType = "Sales", EntityId = salesId.ToString(), AfterJson = $"{{\"batchId\":\"{batchId}\",\"quantity\":{quantity}}}", OccurredAt = DateTimeOffset.UtcNow }, cancellationToken);
    }

    public async Task ReverseAsync(Guid salesId, CancellationToken cancellationToken = default)
    {
        if (inventory is null) throw new InvalidOperationException("Inventory persistence is not configured.");
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var sale = await db.Sales.SingleOrDefaultAsync(x => x.Id == salesId, cancellationToken) ?? throw new InvalidOperationException("Sale does not exist.");
        if (sale.Status != SalesDocumentStatus.Posted) throw new InvalidOperationException("Only posted sales can be reversed.");
        var allocations = await db.SalesAllocations.Join(db.SalesLines, a => a.SalesLineId, l => l.Id, (a, l) => new { a, l }).Where(x => x.l.SalesId == salesId).ToListAsync(cancellationToken);
        if (allocations.Count == 0) throw new InvalidOperationException("Posted sale has no stock allocation.");
        foreach (var item in allocations)
            await inventory.PostMovementAsync(new StockReceipt(item.l.ProductId, item.a.BatchId, BoxQuantity.Positive(item.a.Quantity), StockCondition.Available, $"SALE-REVERSAL:{salesId}", DateTimeOffset.UtcNow), cancellationToken);
        sale.Status = SalesDocumentStatus.Reversed;
        await SqliteRetryPolicy.SaveChangesAsync(db, cancellationToken);
        if (audit is not null) await audit.AppendAsync(new AuditEntryRecord { Actor = "desktop", Action = "reverse", EntityType = "Sales", EntityId = salesId.ToString(), AfterJson = $"{{\"allocations\":{allocations.Count}}}", OccurredAt = DateTimeOffset.UtcNow }, cancellationToken);
    }

    public async Task ReturnAsync(SalesReturn salesReturn, Guid batchId, CancellationToken cancellationToken = default)
    {
        if (inventory is null) throw new InvalidOperationException("Inventory persistence is not configured.");
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var line = await db.SalesLines.SingleOrDefaultAsync(x => x.Id == salesReturn.SalesLineId && x.SalesId == salesReturn.SalesId, cancellationToken) ?? throw new InvalidOperationException("Sales line does not exist.");
        var allocated = await db.SalesAllocations.Where(x => x.SalesLineId == line.Id && x.BatchId == batchId).SumAsync(x => x.Quantity, cancellationToken);
        var returned = await db.SalesReturns.Where(x => x.SalesLineId == line.Id).SumAsync(x => x.Quantity, cancellationToken);
        if (salesReturn.Quantity > allocated - returned) throw new InvalidOperationException("Return quantity exceeds the sold allocation.");
        await inventory.PostMovementAsync(new StockReceipt(line.ProductId, batchId, BoxQuantity.Positive(salesReturn.Quantity), StockCondition.Available, $"RETURN:{salesReturn.Reference}", DateTimeOffset.UtcNow), cancellationToken);
        db.SalesReturns.Add(new SalesReturnRecord { Id = Guid.NewGuid(), SalesId = salesReturn.SalesId, SalesLineId = salesReturn.SalesLineId, Quantity = salesReturn.Quantity, Reference = salesReturn.Reference, CreatedAt = DateTimeOffset.UtcNow });
        await SqliteRetryPolicy.SaveChangesAsync(db, cancellationToken);
        if (audit is not null)
            await audit.AppendAsync(new AuditEntryRecord { Actor = "desktop", Action = "return", EntityType = "SalesReturn", EntityId = salesReturn.Reference, AfterJson = $"{{\"salesId\":\"{salesReturn.SalesId}\",\"batchId\":\"{batchId}\",\"quantity\":{salesReturn.Quantity}}}", OccurredAt = DateTimeOffset.UtcNow }, cancellationToken);
    }
}
