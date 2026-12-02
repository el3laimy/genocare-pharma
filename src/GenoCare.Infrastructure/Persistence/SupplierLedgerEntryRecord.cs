namespace GenoCare.Infrastructure.Persistence;

public sealed class SupplierLedgerEntryRecord
{
    public long Id { get; set; }
    public Guid SupplierId { get; set; }
    public Guid PurchaseId { get; set; }
    public decimal Amount { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
}
