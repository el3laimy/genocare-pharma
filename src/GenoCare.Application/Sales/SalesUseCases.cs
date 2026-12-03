using GenoCare.Domain.Sales;
namespace GenoCare.Application.Sales;
public static class SalesUseCases
{
    public static IReadOnlyList<FefoCandidate> SuggestFefo(IEnumerable<FefoCandidate> candidates, int requestedQuantity) => FefoAllocator.Suggest(candidates, requestedQuantity);
}
