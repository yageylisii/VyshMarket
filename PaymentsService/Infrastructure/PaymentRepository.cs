using Microsoft.EntityFrameworkCore;
using PaymentsService.Domain;
using PaymentsService.UseCases;

namespace PaymentsService.Infrastructure;

// выполняет операции с балансом и сохраняет результаты оплаты в SQLite
public class PaymentRepository(PaymentsDb db) : IPaymentRepository
{
    public Task<Account?> FindAsync(string userId, CancellationToken token) =>
        db.Accounts.SingleOrDefaultAsync(account => account.UserId == userId, token);

    public async Task<bool> CreateAsync(string userId, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        if (await FindAsync(userId, token) is not null)
            return false;

        db.Accounts.Add(new Account { UserId = userId });
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return true;
    }

    public async Task<Account?> TopUpAsync(string userId, decimal amount, CancellationToken token)
    {
        // начинаем транзакцию до чтения баланса, чтобы параллельные операции выполнялись по очереди
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var account = await FindAsync(userId, token);
        if (account is null)
            return null;

        if (!account.TryTopUp(amount))
            throw new ArgumentOutOfRangeException(nameof(amount));

        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return account;
    }

    public async Task ProcessAsync(PaymentRequest request, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        // запись в Inbox означает, что этот заказ уже обработан, даже если брокер доставил его повторно
        if (await db.Inbox.AnyAsync(item => item.OrderId == request.OrderId, token))
            return;

        var account = await FindAsync(request.UserId, token);
        var success = account is not null && account.TryDebit(request.Amount);
        // фиксируем запрос, изменение баланса и результат оплаты одной транзакцией
        db.Inbox.Add(request);
        db.Outbox.Add(new PaymentResult(request.OrderId, success));
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }
}
