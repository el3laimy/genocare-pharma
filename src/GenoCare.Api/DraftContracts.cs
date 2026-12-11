namespace GenoCare.Api;

public sealed record DraftInvoice(string CustomerId, IReadOnlyList<DraftLine> Lines);
public sealed record DraftLine(string ProductId, int Quantity);
