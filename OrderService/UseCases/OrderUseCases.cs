using OrderService.Domain;

namespace OrderService.UseCases;

// создаёт заказы, проверяет их принадлежность пользователю и применяет результаты оплаты
public class OrderUseCases(IOrderRepository repository)
{
    public async Task<Order> CreateAsync(string userId, decimal amount, string description, CancellationToken token)
    {
        var order = new Order { UserId = userId, Amount = amount, Description = description };
        await repository.SaveWithPaymentRequestAsync(order, token);
        return order;
    }

    public Task<List<Order>> ListAsync(string userId, CancellationToken token) =>
        repository.ListAsync(userId, token);

    public async Task<Order?> GetAsync(string userId, Guid id, CancellationToken token)
    {
        var order = await repository.FindAsync(id, token);
        return order?.UserId == userId ? order : null;
    }

    public async Task ApplyPaymentAsync(Guid id, bool success, CancellationToken token)
    {
        var order = await repository.FindAsync(id, token);
        if (order is null)
            return;

        order.ApplyPayment(success);
        await repository.SaveChangesAsync(token);
    }
}
