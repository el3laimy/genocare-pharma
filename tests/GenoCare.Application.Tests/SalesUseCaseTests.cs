using GenoCare.Application.Sales;
using GenoCare.Domain.Sales;
using Xunit;
namespace GenoCare.Application.Tests;
public sealed class SalesUseCaseTests
{
    [Fact]
    public void FefoSuggestionIsAvailableThroughApplicationLayer()
    {
        var result = SalesUseCases.SuggestFefo([new FefoCandidate(Guid.NewGuid(), new DateOnly(2028, 1, 1), 3)], 2);
        Assert.Equal(2, result.Single().AvailableQuantity);
    }
}
