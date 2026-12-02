using GenoCare.Domain.Purchasing;
using Xunit;

namespace GenoCare.Domain.Tests;

public sealed class PurchasingTests
{
    [Fact]
    public void PartialReceiptsKeepRemainingQuantityAndStatus()
    {
        var productId = Guid.NewGuid();
        var purchase = Purchase.Create(Guid.NewGuid(), "PO-1", [new PurchaseLine(productId, 10, 3.5m)]);
        purchase.Lines[0].Receive(4);
        Assert.Equal(PurchaseStatus.PartiallyReceived, purchase.Status);
        Assert.Equal(6, purchase.Lines[0].RemainingQuantity);
        purchase.Lines[0].Receive(6);
        Assert.Equal(PurchaseStatus.Received, purchase.Status);
    }
}
