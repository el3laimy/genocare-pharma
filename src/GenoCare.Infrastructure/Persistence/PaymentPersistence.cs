using GenoCare.Domain.Parties;
using Microsoft.EntityFrameworkCore;

namespace GenoCare.Infrastructure.Persistence;

public sealed class PaymentPersistence(IDbContextFactory<GenoCareDbContext> contextFactory, AuditPersistence? audit = null)
{
    public async Task AddAsync(Payment payment, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(payment);
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        if (!await db.Parties.AnyAsync(x => x.Id == payment.CustomerId && x.Kind == PartyKind.Customer, cancellationToken))
            throw new InvalidOperationException("Customer does not exist.");
        db.Payments.Add(new PaymentRecord { Id = Guid.NewGuid(), CustomerId = payment.CustomerId, Amount = payment.Amount, Reference = payment.Reference, OccurredAt = payment.OccurredAt });
        await SqliteRetryPolicy.SaveChangesAsync(db, cancellationToken);
        if (audit is not null) await audit.AppendAsync(new AuditEntryRecord { Actor = "desktop", Action = "create", EntityType = "Payment", EntityId = payment.Reference, AfterJson = $"{{\"amount\":{payment.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture)}}}", OccurredAt = DateTimeOffset.UtcNow }, cancellationToken);
    }

    public async Task<decimal> GetCustomerPaymentsAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Payments.Where(x => x.CustomerId == customerId).SumAsync(x => x.Amount, cancellationToken);
    }

    public async Task<decimal> GetCustomerBalanceAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var opening = await db.Parties.Where(x => x.Id == customerId && x.Kind == PartyKind.Customer).Select(x => (decimal?)x.OpeningBalance).SingleOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException("Customer does not exist.");
        var salesLines = await db.Sales.Where(x => x.CustomerId == customerId && x.Status == GenoCare.Domain.Sales.SalesDocumentStatus.Posted)
            .Join(db.SalesLines, sale => sale.Id, line => line.SalesId, (_, line) => new { line.UnitPrice, line.Discount }).ToListAsync(cancellationToken);
        var salesTotal = salesLines.Sum(x => x.UnitPrice - x.Discount);
        var paymentsTotal = await db.Payments.Where(x => x.CustomerId == customerId).SumAsync(x => x.Amount, cancellationToken);
        return opening + salesTotal - paymentsTotal;
    }
}
