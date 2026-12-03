using GenoCare.Domain.Sales;
using Xunit;

namespace GenoCare.Domain.Tests;

public sealed class SalesTests
{
    [Fact]
    public void SalesLineKeepsPriceAndDiscountSnapshot()
    {
        var line = SalesLine.Create(Guid.NewGuid(), 3, 12.5m, 1.5m, 1);
        var order = SalesOrder.Create(Guid.NewGuid(), "SO-001", [line]);
        Assert.Equal(33m, order.Total);
        Assert.Equal(1, order.Lines[0].BonusQuantity);
    }

    [Fact]
    public void PostedOrderCannotBePostedTwice()
    {
        var order = SalesOrder.Create(Guid.NewGuid(), "SO-002", [SalesLine.Create(Guid.NewGuid(), 1, 5)]);
        order.Post();
        Assert.Throws<InvalidOperationException>(() => order.Post());
    }

    [Fact]
    public void ReversedOrderCannotBeReversedTwice()
    {
        var order = SalesOrder.Create(Guid.NewGuid(), "SO-003", [SalesLine.Create(Guid.NewGuid(), 1, 5)]);
        Assert.Throws<InvalidOperationException>(() => order.Reverse());
        order.Post();
        order.Reverse();
        Assert.Equal(SalesDocumentStatus.Reversed, order.Status);
        Assert.Throws<InvalidOperationException>(() => order.Reverse());
    }
}
