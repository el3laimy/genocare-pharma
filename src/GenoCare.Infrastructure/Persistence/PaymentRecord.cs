namespace GenoCare.Infrastructure.Persistence;

public sealed class PaymentRecord
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public decimal Amount { get; set; }
    public string Reference { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
}
