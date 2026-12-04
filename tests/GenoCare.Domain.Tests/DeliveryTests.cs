using GenoCare.Domain.Sales;
using Xunit;
namespace GenoCare.Domain.Tests;
public sealed class DeliveryTests
{
    [Fact]
    public void DeliveryFollowsDispatchLifecycle()
    { var delivery = Delivery.Create(Guid.NewGuid(), "مندوب 1"); Assert.Throws<InvalidOperationException>(() => delivery.Complete()); delivery.Dispatch(); delivery.Complete(); Assert.Equal(DeliveryStatus.Delivered, delivery.Status); Assert.Throws<InvalidOperationException>(() => delivery.Fail()); }
}
