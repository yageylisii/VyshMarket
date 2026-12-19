using OrderService.Domain;

namespace OrderService.UseCases;

// определяет операции хранения заказов и заданий на оплату
public interface IOrderRepository
{
    Task SaveWithPaymentRequestAsync(Order order, CancellationToken token);
    Task<List<Order>> ListAsync(string userId, CancellationToken token);
    Task<Order?> FindAsync(Guid id, CancellationToken token);
    Task SaveChangesAsync(CancellationToken token);
}
