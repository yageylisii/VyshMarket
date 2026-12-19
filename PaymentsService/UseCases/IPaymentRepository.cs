using PaymentsService.Domain;

namespace PaymentsService.UseCases;

// запрос на списание суммы заказа со счёта пользователя
public record PaymentRequest(Guid OrderId, string UserId, decimal Amount);
// результат оплаты, который сервис заказов сопоставляет с заказом по идентификатору
public record PaymentResult(Guid OrderId, bool Success);

// определяет операции со счетами и обработку запросов на оплату
public interface IPaymentRepository
{
    Task<Account?> FindAsync(string userId, CancellationToken token);
    Task<bool> CreateAsync(string userId, CancellationToken token);
    Task<Account?> TopUpAsync(string userId, decimal amount, CancellationToken token);
    Task ProcessAsync(PaymentRequest request, CancellationToken token);
}
