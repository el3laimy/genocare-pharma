using GenoCare.Domain.Inventory;

namespace GenoCare.Application.Inventory;

public static class StocktakeUseCases
{
    public static StockAdjustment CreateAdjustment(Guid productId, Guid batchId, int absoluteDifference, AdjustmentDirection direction, StockCondition condition, string reference, DateTimeOffset occurredAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(absoluteDifference);
        return new StockAdjustment(productId, batchId, BoxQuantity.Positive(absoluteDifference), direction, condition, reference, occurredAt);
    }
}
