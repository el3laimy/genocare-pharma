using GenoCare.Domain.Inventory;
using GenoCare.Application.Catalog;
using Microsoft.EntityFrameworkCore;
using GenoCare.Domain.Sales;

namespace GenoCare.Infrastructure.Persistence;

public sealed class InventoryPersistence(IDbContextFactory<GenoCareDbContext> contextFactory) : IInventoryReadStore, IInventoryWriter
{
    public sealed record StockReportRow(Guid ProductId, Guid BatchId, DateOnly ExpiryDate, int Available, int Quarantined, int Damaged);
    public sealed record ExpiryAlertRow(Guid ProductId, Guid BatchId, DateOnly ExpiryDate, int Available, int DaysUntilExpiry);

    public async Task<IReadOnlyList<StockReportRow>> ListStockReportAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var batches = await db.Batches.AsNoTracking().OrderBy(x => x.ExpiryDate).ToListAsync(cancellationToken);
        var rows = new List<StockReportRow>(batches.Count);
        foreach (var batch in batches)
        {
            var balance = await GetBalanceAsync(db, batch.Id, cancellationToken);
            rows.Add(new StockReportRow(batch.ProductId, batch.Id, batch.ExpiryDate, balance.Available, balance.Quarantined, balance.Damaged));
        }
        return rows;
    }

    public async Task<IReadOnlyList<ExpiryAlertRow>> ListExpiryAlertsAsync(int days = 90, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(days);
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var lastAlertDate = today.AddDays(days);
        var batches = await db.Batches.AsNoTracking()
            .Where(x => x.ExpiryDate >= today && x.ExpiryDate <= lastAlertDate)
            .OrderBy(x => x.ExpiryDate)
            .ToListAsync(cancellationToken);
        var rows = new List<ExpiryAlertRow>(batches.Count);
        foreach (var batch in batches)
        {
            var available = (await GetBalanceAsync(db, batch.Id, cancellationToken)).Available;
            if (available > 0)
                rows.Add(new ExpiryAlertRow(batch.ProductId, batch.Id, batch.ExpiryDate, available, batch.ExpiryDate.DayNumber - today.DayNumber));
        }
        return rows;
    }

    public async Task<IReadOnlyList<StockMovementRecord>> ListMovementReportAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var movements = await db.StockMovements.AsNoTracking().ToListAsync(cancellationToken);
        return movements.OrderByDescending(x => x.OccurredAt).ThenByDescending(x => x.Id).ToList();
    }
    public async Task PostMovementAsync(StockMovement movement, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(movement);
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (await db.StockMovements.AnyAsync(x => x.TransactionId == movement.Id, cancellationToken))
            throw new InvalidOperationException("This stock transaction has already been posted.");
        await EnsureBatchBelongsToProductAsync(db, movement.ProductId, movement.BatchId, cancellationToken);
        if (movement is StockIssue && movement.Condition != StockCondition.Available)
            throw new InvalidOperationException("Stock issues must use available stock.");
        if (movement is StockIssue)
            await EnsureConditionQuantityAsync(db, movement.BatchId, StockCondition.Available, movement.Quantity.Value, cancellationToken);
        if (movement is StockAdjustment { Direction: AdjustmentDirection.Decrease } adjustment)
            await EnsureConditionQuantityAsync(db, adjustment.BatchId, adjustment.Condition, adjustment.Quantity.Value, cancellationToken);
        db.StockMovements.Add(ToRecord(movement, movement.Id));
        await SqliteRetryPolicy.SaveChangesAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task PostTransitionAsync(InventoryStatusTransition transition, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transition);
        var movements = transition.ToMovements();
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (await db.StockMovements.AnyAsync(x => x.TransactionId == transition.Id, cancellationToken))
            throw new InvalidOperationException("This status transition has already been posted.");
        await EnsureBatchBelongsToProductAsync(db, transition.ProductId, transition.BatchId, cancellationToken);
        var balance = await GetBalanceAsync(db, transition.BatchId, cancellationToken);
        var sourceQuantity = balance.For(transition.From);
        if (sourceQuantity < transition.Quantity.Value)
            throw new InvalidOperationException("The source condition does not have enough stock.");
        db.StockMovements.AddRange(movements.Select((movement, index) => ToRecord(movement, transition.Id, index)));
        await SqliteRetryPolicy.SaveChangesAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<StockBalance> GetBalanceAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await EnsureBatchExistsAsync(db, batchId, cancellationToken);
        return await GetBalanceAsync(db, batchId, cancellationToken);
    }

    public async Task<IReadOnlyList<FefoCandidate>> ListFefoCandidatesAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var batches = await db.Batches.AsNoTracking().Where(x => x.ProductId == productId && x.ExpiryDate >= today).OrderBy(x => x.ExpiryDate).ToListAsync(cancellationToken);
        var result = new List<FefoCandidate>();
        foreach (var batch in batches)
        {
            var balance = await GetBalanceAsync(db, batch.Id, cancellationToken);
            result.Add(new FefoCandidate(batch.Id, batch.ExpiryDate, balance.Available));
        }
        return result;
    }

    private static async Task EnsureBatchExistsAsync(GenoCareDbContext db, Guid batchId,
        CancellationToken cancellationToken)
    {
        if (!await db.Batches.AnyAsync(x => x.Id == batchId, cancellationToken))
            throw new InvalidOperationException("The referenced batch does not exist.");
    }

    private static async Task EnsureConditionQuantityAsync(GenoCareDbContext db, Guid batchId,
        StockCondition condition, int quantity, CancellationToken cancellationToken)
    {
        var balance = await GetBalanceAsync(db, batchId, cancellationToken);
        if (balance.For(condition) < quantity)
            throw new InvalidOperationException($"Insufficient {condition} stock.");
    }

    private static async Task EnsureBatchBelongsToProductAsync(GenoCareDbContext db, Guid productId,
        Guid batchId, CancellationToken cancellationToken)
    {
        var batchProductId = await db.Batches.Where(x => x.Id == batchId).Select(x => (Guid?)x.ProductId)
            .SingleOrDefaultAsync(cancellationToken);
        if (batchProductId is null)
            throw new InvalidOperationException("The referenced batch does not exist.");
        if (batchProductId.Value != productId)
            throw new InvalidOperationException("The movement product does not match the batch product.");
    }

    private static async Task<StockBalance> GetBalanceAsync(GenoCareDbContext db, Guid batchId, CancellationToken cancellationToken)
    {
        var records = await db.StockMovements.Where(x => x.BatchId == batchId).ToListAsync(cancellationToken);
        return StockBalance.FromMovements(records.Select(ToDomain), batchId);
    }

    private static StockMovementRecord ToRecord(StockMovement movement, Guid transactionId, int entryIndex = 0) => new()
    {
        Id = entryIndex == 0 ? movement.Id : Guid.NewGuid(),
        TransactionId = transactionId,
        EntryIndex = entryIndex,
        ProductId = movement.ProductId,
        BatchId = movement.BatchId,
        Quantity = movement.Quantity.Value,
        Condition = movement.Condition,
        Direction = movement is StockAdjustment adjustment ? adjustment.Direction : null,
        Kind = movement switch
        {
            StockReceipt => PersistedMovementKind.Receipt,
            OpeningStock => PersistedMovementKind.OpeningStock,
            StockIssue => PersistedMovementKind.Issue,
            StockAdjustment => PersistedMovementKind.Adjustment,
            _ => throw new ArgumentOutOfRangeException(nameof(movement))
        },
        SourceReference = movement.SourceReference,
        OccurredAt = movement.OccurredAt
    };

    private static StockMovement ToDomain(StockMovementRecord record) => record.Kind switch
    {
        PersistedMovementKind.Receipt => new StockReceipt(record.ProductId, record.BatchId, BoxQuantity.Positive(record.Quantity), record.Condition, record.SourceReference, record.OccurredAt, record.Id),
        PersistedMovementKind.OpeningStock => new OpeningStock(record.ProductId, record.BatchId, BoxQuantity.Positive(record.Quantity), record.Condition, record.SourceReference, record.OccurredAt, record.Id),
        PersistedMovementKind.Issue => new StockIssue(record.ProductId, record.BatchId, BoxQuantity.Positive(record.Quantity), record.Condition, record.SourceReference, record.OccurredAt, record.Id),
        PersistedMovementKind.Adjustment when record.Direction is AdjustmentDirection direction => new StockAdjustment(record.ProductId, record.BatchId, BoxQuantity.Positive(record.Quantity), direction, record.Condition, record.SourceReference, record.OccurredAt, record.Id),
        _ => throw new InvalidOperationException("Persisted movement is invalid.")
    };
}

internal static class StockBalanceExtensions
{
    public static int For(this StockBalance balance, StockCondition condition) => condition switch
    {
        StockCondition.Available => balance.Available,
        StockCondition.Quarantined => balance.Quarantined,
        StockCondition.Damaged => balance.Damaged,
        _ => throw new ArgumentOutOfRangeException(nameof(condition))
    };
}
