using PaymentsService.Domain;
using Xunit;

namespace VyshMarket.Tests;

// проверяем списание и сохранение баланса при отказе
public class AccountTests
{
    [Fact]
    public void Debit_SubtractsExactAmount()
    {
        var account = new Account { UserId = "1" };
        Assert.True(account.TryTopUp(100m));

        Assert.True(account.TryDebit(40.25m));
        Assert.Equal(59.75m, account.Balance);
    }

    [Fact]
    public void Debit_InsufficientFunds_KeepsBalance()
    {
        var account = new Account { UserId = "1" };
        Assert.True(account.TryTopUp(100m));

        Assert.False(account.TryDebit(100.01m));
        Assert.Equal(100m, account.Balance);
    }
}
