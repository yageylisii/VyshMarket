using Microsoft.EntityFrameworkCore;
using OrderService.Domain;
using OrderService.UseCases;

namespace OrderService.Infrastructure;

// сохраняет заказы вместе с заданиями на оплату и выбирает заказы пользователя
public class OrderRepository(OrdersDb db) : IOrderRepository
{
    public async Task SaveWithPaymentRequestAsync(Order order, CancellationToken token)
    {
        db.Orders.Add(order);
        db.Outbox.Add(new PaymentRequest(order.Id, order.UserId, order.Amount));
        // сохраняем заказ и задание на оплату одной транзакцией
        await db.SaveChangesAsync(token);
    }

    public Task<List<Order>> ListAsync(string userId, CancellationToken token) =>
        db.Orders.AsNoTracking().Where(order => order.UserId == userId).ToListAsync(token);

    public Task<Order?> FindAsync(Guid id, CancellationToken token) =>
        db.Orders.SingleOrDefaultAsync(order => order.Id == id, token);

    public Task SaveChangesAsync(CancellationToken token) => db.SaveChangesAsync(token);
}
