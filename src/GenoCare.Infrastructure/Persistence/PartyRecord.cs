using GenoCare.Domain.Parties;

namespace GenoCare.Infrastructure.Persistence;

public sealed class PartyRecord
{
    public Guid Id { get; set; }
    public PartyKind Kind { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public decimal OpeningBalance { get; set; }
    public bool IsActive { get; set; }
}
