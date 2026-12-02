namespace GenoCare.Domain.Parties;

public enum PartyKind { Customer = 1, Supplier = 2 }

public sealed class Party
{
    private Party() { Name = string.Empty; }
    private Party(Guid id, PartyKind kind, string name, string? phone, decimal openingBalance)
    { Id = id; Kind = kind; Name = name; Phone = phone; OpeningBalance = openingBalance; }

    public Guid Id { get; }
    public PartyKind Kind { get; }
    public string Name { get; private set; }
    public string? Phone { get; private set; }
    public decimal OpeningBalance { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static Party Create(PartyKind kind, string name, string? phone = null, decimal openingBalance = 0, Guid? id = null)
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200) throw new ArgumentException("Name is required and cannot exceed 200 characters.", nameof(name));
        ArgumentOutOfRangeException.ThrowIfNegative(openingBalance);
        return new Party(id ?? Guid.NewGuid(), kind, name.Trim(), phone?.Trim(), openingBalance);
    }
}
