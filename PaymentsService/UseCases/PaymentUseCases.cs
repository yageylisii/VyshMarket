using PaymentsService.Domain;

namespace PaymentsService.UseCases;

// объединяет операции со счётом и оплату заказов
public class PaymentUseCases(IPaymentRepository repository)
{
    public Task<bool> CreateAsync(string userId, CancellationToken token) =>
        repository.CreateAsync(userId, token);

    public Task<Account?> GetAsync(string userId, CancellationToken token) =>
        repository.FindAsync(userId, token);

    public Task<Account?> TopUpAsync(string userId, decimal amount, CancellationToken token) =>
        repository.TopUpAsync(userId, amount, token);

    public Task PayAsync(PaymentRequest request, CancellationToken token) =>
        repository.ProcessAsync(request, token);
}
