namespace GenoCare.Domain.Sales;

public enum SalesDocumentStatus { Draft = 1, Posted = 2, Reversed = 3 }

public sealed record SalesLine(Guid ProductId, int Quantity, decimal UnitPrice, decimal Discount, int BonusQuantity)
{
    public decimal NetUnitPrice => UnitPrice - Discount;
    public decimal Total => NetUnitPrice * Quantity;
    public static SalesLine Create(Guid productId, int quantity, decimal unitPrice, decimal discount = 0, int bonusQuantity = 0)
    {
        if (productId == Guid.Empty || quantity <= 0 || unitPrice < 0 || discount < 0 || discount > unitPrice || bonusQuantity < 0)
            throw new ArgumentException("Sales line is invalid.");
        return new SalesLine(productId, quantity, unitPrice, discount, bonusQuantity);
    }
}

public sealed class SalesOrder
{
    private SalesOrder(Guid id, Guid customerId, string reference, IEnumerable<SalesLine> lines)
    { Id = id; CustomerId = customerId; Reference = reference; Lines = lines.ToList(); }
    public Guid Id { get; }
    public Guid CustomerId { get; }
    public string Reference { get; }
    public List<SalesLine> Lines { get; }
    public SalesDocumentStatus Status { get; private set; } = SalesDocumentStatus.Draft;
    public decimal Total => Lines.Sum(x => x.Total);
    public static SalesOrder Create(Guid customerId, string reference, IEnumerable<SalesLine> lines, Guid? id = null)
    {
        if (customerId == Guid.Empty) throw new ArgumentException("Customer is required.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(reference)) throw new ArgumentException("Reference is required.", nameof(reference));
        var materialized = lines?.ToList() ?? throw new ArgumentNullException(nameof(lines));
        if (materialized.Count == 0) throw new ArgumentException("At least one line is required.", nameof(lines));
        return new SalesOrder(id ?? Guid.NewGuid(), customerId, reference.Trim(), materialized);
    }
    public void Post() { if (Status != SalesDocumentStatus.Draft) throw new InvalidOperationException("Only drafts can be posted."); Status = SalesDocumentStatus.Posted; }
    public void Reverse() { if (Status != SalesDocumentStatus.Posted) throw new InvalidOperationException("Only posted sales can be reversed."); Status = SalesDocumentStatus.Reversed; }
}
