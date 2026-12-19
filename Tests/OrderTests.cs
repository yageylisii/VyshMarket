using OrderService.Domain;
using Xunit;

namespace VyshMarket.Tests;

// проверяем оба исхода оплаты и защиту итогового статуса
public class OrderTests
{
    [Theory]
    [InlineData(true, OrderStatus.FINISHED)]
    [InlineData(false, OrderStatus.CANCELLED)]
    public void ApplyPayment_FirstResultDeterminesFinalStatus(bool success, OrderStatus expected)
    {
        var order = new Order { UserId = "1", Amount = 450m, Description = "Кружка" };
        Assert.Equal(OrderStatus.NEW, order.Status);

        order.ApplyPayment(success);
        Assert.Equal(expected, order.Status);

        order.ApplyPayment(!success);
        Assert.Equal(expected, order.Status);
    }
}
