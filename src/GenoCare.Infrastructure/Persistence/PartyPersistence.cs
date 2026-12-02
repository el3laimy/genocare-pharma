using GenoCare.Domain.Parties;
using Microsoft.EntityFrameworkCore;

namespace GenoCare.Infrastructure.Persistence;

public sealed class PartyPersistence(IDbContextFactory<GenoCareDbContext> contextFactory)
{
    public async Task AddAsync(Party party, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(party);
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        db.Parties.Add(new PartyRecord { Id = party.Id, Kind = party.Kind, Name = party.Name, Phone = party.Phone, OpeningBalance = party.OpeningBalance, IsActive = party.IsActive });
        await SqliteRetryPolicy.SaveChangesAsync(db, cancellationToken);
    }

    public async Task<IReadOnlyList<PartyRecord>> ListAsync(PartyKind kind, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Parties.AsNoTracking().Where(x => x.Kind == kind).OrderBy(x => x.Name).ToListAsync(cancellationToken);
    }
}
