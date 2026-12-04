namespace GenoCare.Domain.Sales;
public enum DeliveryStatus { Pending = 1, OutForDelivery = 2, Delivered = 3, Failed = 4 }
public sealed class Delivery
{
    private Delivery(Guid id, Guid salesId, string? representative) { Id = id; SalesId = salesId; Representative = representative; }
    public Guid Id { get; } public Guid SalesId { get; } public string? Representative { get; private set; } public DeliveryStatus Status { get; private set; } = DeliveryStatus.Pending;
    public static Delivery Create(Guid salesId, string? representative = null, Guid? id = null) { if (salesId == Guid.Empty) throw new ArgumentException("Sale is required.", nameof(salesId)); return new Delivery(id ?? Guid.NewGuid(), salesId, string.IsNullOrWhiteSpace(representative) ? null : representative.Trim()); }
    public void Dispatch() { if (Status != DeliveryStatus.Pending) throw new InvalidOperationException("Only pending deliveries can be dispatched."); Status = DeliveryStatus.OutForDelivery; }
    public void Complete() { if (Status != DeliveryStatus.OutForDelivery) throw new InvalidOperationException("Only dispatched deliveries can be completed."); Status = DeliveryStatus.Delivered; }
    public void Fail() { if (Status != DeliveryStatus.OutForDelivery) throw new InvalidOperationException("Only dispatched deliveries can fail."); Status = DeliveryStatus.Failed; }
}
