namespace GenoCare.Domain.Sales;
public sealed record SalesReturn(Guid SalesId, Guid SalesLineId, int Quantity, string Reference)
{
    public static SalesReturn Create(Guid salesId, Guid salesLineId, int quantity, string reference)
    {
        if (salesId == Guid.Empty || salesLineId == Guid.Empty) throw new ArgumentException("Sale and line are required.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        if (string.IsNullOrWhiteSpace(reference)) throw new ArgumentException("Reference is required.", nameof(reference));
        return new SalesReturn(salesId, salesLineId, quantity, reference.Trim());
    }
}
