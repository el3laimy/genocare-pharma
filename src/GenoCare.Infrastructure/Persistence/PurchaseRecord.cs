using GenoCare.Domain.Purchasing;

namespace GenoCare.Infrastructure.Persistence;

public sealed class PurchaseRecord
{
    public Guid Id { get; set; }
    public Guid SupplierId { get; set; }
    public string Reference { get; set; } = string.Empty;
    public PurchaseStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
