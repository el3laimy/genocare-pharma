using GenoCare.Domain.Sales;
using Xunit;

namespace GenoCare.Domain.Tests;

public sealed class FefoTests
{
    [Fact]
    public void SuggestUsesEarliestExpiryAndSplitsQuantity()
    {
        var first = Guid.NewGuid(); var second = Guid.NewGuid();
        var result = FefoAllocator.Suggest([
            new FefoCandidate(second, new DateOnly(2028, 2, 1), 5),
            new FefoCandidate(first, new DateOnly(2028, 1, 1), 2)], 4);
        Assert.Equal(first, result[0].BatchId); Assert.Equal(2, result[0].AvailableQuantity);
        Assert.Equal(second, result[1].BatchId); Assert.Equal(2, result[1].AvailableQuantity);
    }
}
