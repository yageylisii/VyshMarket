using Microsoft.EntityFrameworkCore;
using OrderService.Domain;

namespace OrderService.Infrastructure;

// связывает заказы и очередь исходящих платежных запросов с таблицами SQLite
public class OrdersDb(DbContextOptions<OrdersDb> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<PaymentRequest> Outbox => Set<PaymentRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // при сохранении проверяем исходный статус, чтобы не перезаписать параллельное изменение
        modelBuilder.Entity<Order>().Property(order => order.Status).HasConversion<string>().IsConcurrencyToken();
        modelBuilder.Entity<PaymentRequest>().HasKey(message => message.OrderId);
    }
}

// запрос на списание суммы заказа со счёта пользователя
public record PaymentRequest(Guid OrderId, string UserId, decimal Amount);
