using GenoCare.Domain.Sales;
namespace GenoCare.Infrastructure.Persistence;
public sealed class DeliveryRecord { public Guid Id { get; set; } public Guid SalesId { get; set; } public string? Representative { get; set; } public DeliveryStatus Status { get; set; } public DateTimeOffset UpdatedAt { get; set; } }
