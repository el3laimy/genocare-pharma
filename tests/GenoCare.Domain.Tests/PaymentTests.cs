using GenoCare.Domain.Parties;
using Xunit;

namespace GenoCare.Domain.Tests;

public sealed class PaymentTests
{
    [Fact]
    public void PaymentRequiresPositiveAmountAndCustomer()
    {
        var customer = Guid.NewGuid();
        var payment = Payment.Create(customer, 25m, "PAY-001", DateTimeOffset.UtcNow);
        Assert.Equal(customer, payment.CustomerId);
        Assert.Equal(25m, payment.Amount);
        Assert.Throws<ArgumentOutOfRangeException>(() => Payment.Create(customer, 0, "PAY-002", DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentException>(() => Payment.Create(Guid.Empty, 1, "PAY-003", DateTimeOffset.UtcNow));
    }
}
