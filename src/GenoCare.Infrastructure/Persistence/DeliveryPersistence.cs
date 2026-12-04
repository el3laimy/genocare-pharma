using GenoCare.Domain.Sales;
using Microsoft.EntityFrameworkCore;
namespace GenoCare.Infrastructure.Persistence;
public sealed class DeliveryPersistence(IDbContextFactory<GenoCareDbContext> contextFactory)
{
    public async Task CreateAsync(Delivery delivery, CancellationToken cancellationToken = default)
    { await using var db = await contextFactory.CreateDbContextAsync(cancellationToken); if (!await db.Sales.AnyAsync(x => x.Id == delivery.SalesId && x.Status == SalesDocumentStatus.Posted, cancellationToken)) throw new InvalidOperationException("Only posted sales can be delivered."); db.Deliveries.Add(new DeliveryRecord { Id = delivery.Id, SalesId = delivery.SalesId, Representative = delivery.Representative, Status = delivery.Status, UpdatedAt = DateTimeOffset.UtcNow }); await SqliteRetryPolicy.SaveChangesAsync(db, cancellationToken); }
    public async Task UpdateStatusAsync(Guid deliveryId, DeliveryStatus status, CancellationToken cancellationToken = default)
    { await using var db = await contextFactory.CreateDbContextAsync(cancellationToken); var row = await db.Deliveries.SingleOrDefaultAsync(x => x.Id == deliveryId, cancellationToken) ?? throw new InvalidOperationException("Delivery does not exist."); row.Status = status; row.UpdatedAt = DateTimeOffset.UtcNow; await SqliteRetryPolicy.SaveChangesAsync(db, cancellationToken); }
}
