namespace GenoCare.Infrastructure.Persistence;
public sealed class SalesReturnRecord { public Guid Id { get; set; } public Guid SalesId { get; set; } public Guid SalesLineId { get; set; } public int Quantity { get; set; } public string Reference { get; set; } = string.Empty; public DateTimeOffset CreatedAt { get; set; } }
