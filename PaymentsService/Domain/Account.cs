namespace PaymentsService.Domain;

// хранит баланс пользователя и проверяет условия пополнения и списания
public class Account
{
    public required string UserId { get; init; }
    public decimal Balance { get; private set; }

    public static bool IsValidAmount(decimal amount) =>
        amount > 0 && amount == decimal.Round(amount, 2);

    public bool TryTopUp(decimal amount)
    {
        // ограничиваем баланс так, чтобы decimal всегда сохранял копейки
        const decimal maxBalance = 99999999999999999999999999.99m;
        if (!IsValidAmount(amount) || amount > maxBalance - Balance)
            return false;

        Balance += amount;
        return true;
    }

    public bool TryDebit(decimal amount)
    {
        if (!IsValidAmount(amount) || amount > Balance)
            return false;

        Balance -= amount;
        return true;
    }
}
