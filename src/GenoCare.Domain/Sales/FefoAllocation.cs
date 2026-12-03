namespace GenoCare.Domain.Sales;

public sealed record FefoCandidate(Guid BatchId, DateOnly ExpiryDate, int AvailableQuantity);

public static class FefoAllocator
{
    public static IReadOnlyList<FefoCandidate> Suggest(IEnumerable<FefoCandidate> candidates, int requestedQuantity)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(requestedQuantity);
        var ordered = candidates.Where(x => x.AvailableQuantity > 0).OrderBy(x => x.ExpiryDate).ThenBy(x => x.BatchId).ToList();
        var remaining = requestedQuantity;
        var result = new List<FefoCandidate>();
        foreach (var candidate in ordered)
        {
            if (remaining <= 0) break;
            var quantity = Math.Min(remaining, candidate.AvailableQuantity);
            result.Add(candidate with { AvailableQuantity = quantity });
            remaining -= quantity;
        }
        if (remaining > 0) throw new InvalidOperationException("Insufficient available stock for FEFO allocation.");
        return result;
    }
}
