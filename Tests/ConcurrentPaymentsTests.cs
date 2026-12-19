using Microsoft.EntityFrameworkCore;
using PaymentsService.Infrastructure;
using PaymentsService.UseCases;
using Xunit;

namespace VyshMarket.Tests;

// каждая операция работает со своим подключением к общей базе SQLite
public class ConcurrentPaymentsTests
{
    [Fact]
    public async Task ConcurrentTopUpsAndPayments_KeepCorrectBalance()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            await CheckBalanceAsync(Path.Combine(directory.FullName, "payments.db"));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static async Task CheckBalanceAsync(string path)
    {
        var options = new DbContextOptionsBuilder<PaymentsDb>()
            .UseSqlite($"Data Source={path};Pooling=False")
            .Options;
        const string user = "test";
        var token = CancellationToken.None;
        await using (var db = new PaymentsDb(options))
        {
            await db.Database.EnsureCreatedAsync();
            var repository = new PaymentRepository(db);
            await repository.CreateAsync(user, token);
            await repository.TopUpAsync(user, 100m, token);
        }

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task RunOperation(int index)
        {
            await using var db = new PaymentsDb(options);
            var repository = new PaymentRepository(db);
            await start.Task;
            if (index % 2 == 0)
                await repository.TopUpAsync(user, 5.25m, token);
            else
                await repository.ProcessAsync(new PaymentRequest(Guid.NewGuid(), user, 3.10m), token);
        }

        var operations = Enumerable.Range(0, 20).Select(RunOperation).ToArray();
        start.SetResult();
        await Task.WhenAll(operations);

        await using var check = new PaymentsDb(options);
        var account = await check.Accounts.SingleAsync();
        Assert.Equal(121.50m, account.Balance);
        Assert.Equal(10, await check.Inbox.CountAsync());
        Assert.Equal(10, await check.Outbox.CountAsync(result => result.Success));
    }
}
