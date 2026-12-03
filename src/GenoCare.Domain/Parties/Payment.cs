namespace GenoCare.Domain.Parties;

public sealed record Payment(Guid CustomerId, decimal Amount, DateTimeOffset OccurredAt, string Reference)
{
    public static Payment Create(Guid customerId, decimal amount, string reference, DateTimeOffset occurredAt)
    {
        if (customerId == Guid.Empty) throw new ArgumentException("Customer is required.", nameof(customerId));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        if (string.IsNullOrWhiteSpace(reference)) throw new ArgumentException("Reference is required.", nameof(reference));
        return new Payment(customerId, amount, occurredAt, reference.Trim());
    }
}
