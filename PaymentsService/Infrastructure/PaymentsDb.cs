using Microsoft.EntityFrameworkCore;
using PaymentsService.Domain;
using PaymentsService.UseCases;

namespace PaymentsService.Infrastructure;

// связывает счета, обработанные запросы и исходящие результаты оплаты с таблицами SQLite
public class PaymentsDb(DbContextOptions<PaymentsDb> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<PaymentRequest> Inbox => Set<PaymentRequest>();
    public DbSet<PaymentResult> Outbox => Set<PaymentResult>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>().HasKey(account => account.UserId);
        modelBuilder.Entity<PaymentRequest>().HasKey(request => request.OrderId);
        modelBuilder.Entity<PaymentResult>().HasKey(result => result.OrderId);
    }
}
