using GenoCare.Application.Inventory;
using GenoCare.Domain.Inventory;
using Xunit;

namespace GenoCare.Application.Tests;

public sealed class StocktakeUseCaseTests
{
    [Fact]
    public void CreatesAppendOnlyAdjustmentWithDirection()
    {
        var adjustment = StocktakeUseCases.CreateAdjustment(Guid.NewGuid(), Guid.NewGuid(), 3, AdjustmentDirection.Decrease, StockCondition.Available, "COUNT-001", DateTimeOffset.UtcNow);
        Assert.Equal(-3, adjustment.SignedQuantity);
        Assert.Throws<ArgumentOutOfRangeException>(() => StocktakeUseCases.CreateAdjustment(Guid.NewGuid(), Guid.NewGuid(), 0, AdjustmentDirection.Increase, StockCondition.Available, "COUNT-002", DateTimeOffset.UtcNow));
    }
}
