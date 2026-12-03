using GenoCare.Domain.Sales;

namespace GenoCare.Infrastructure.Persistence;

public sealed class SalesRecord
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string Reference { get; set; } = string.Empty;
    public SalesDocumentStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class SalesLineRecord
{
    public Guid Id { get; set; }
    public Guid SalesId { get; set; }
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; }
    public int BonusQuantity { get; set; }
}
