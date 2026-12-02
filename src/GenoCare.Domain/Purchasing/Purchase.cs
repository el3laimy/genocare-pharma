namespace GenoCare.Domain.Purchasing;

public enum PurchaseStatus { Draft = 1, PartiallyReceived = 2, Received = 3 }

public sealed record PurchaseLine(Guid ProductId, int OrderedQuantity, decimal UnitCost)
{
    public int ReceivedQuantity { get; private set; }
    public int RemainingQuantity => OrderedQuantity - ReceivedQuantity;
    public void Receive(int quantity)
    {
        if (quantity <= 0 || quantity > RemainingQuantity) throw new ArgumentOutOfRangeException(nameof(quantity));
        ReceivedQuantity += quantity;
    }
}

public sealed class Purchase
{
    private Purchase() { Reference = string.Empty; Lines = new List<PurchaseLine>(); }
    private Purchase(Guid id, Guid supplierId, string reference, IEnumerable<PurchaseLine> lines)
    { Id = id; SupplierId = supplierId; Reference = reference; Lines = lines.ToList(); }
    public Guid Id { get; }
    public Guid SupplierId { get; }
    public string Reference { get; }
    public List<PurchaseLine> Lines { get; }
    public PurchaseStatus Status => Lines.All(x => x.ReceivedQuantity == 0) ? PurchaseStatus.Draft : Lines.All(x => x.RemainingQuantity == 0) ? PurchaseStatus.Received : PurchaseStatus.PartiallyReceived;
    public static Purchase Create(Guid supplierId, string reference, IEnumerable<PurchaseLine> lines, Guid? id = null)
    {
        if (supplierId == Guid.Empty) throw new ArgumentException("Supplier is required.", nameof(supplierId));
        if (string.IsNullOrWhiteSpace(reference)) throw new ArgumentException("Reference is required.", nameof(reference));
        var materialized = lines?.ToList() ?? throw new ArgumentNullException(nameof(lines));
        if (materialized.Count == 0 || materialized.Any(x => x.ProductId == Guid.Empty || x.OrderedQuantity <= 0 || x.UnitCost < 0)) throw new ArgumentException("Purchase lines are invalid.", nameof(lines));
        return new Purchase(id ?? Guid.NewGuid(), supplierId, reference.Trim(), materialized);
    }
}
