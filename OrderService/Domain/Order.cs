namespace OrderService.Domain;

// возможные состояния заказа до и после обработки платежа
public enum OrderStatus { NEW, FINISHED, CANCELLED }

// хранит данные заказа и управляет переходом в итоговый статус
public class Order
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string UserId { get; init; }
    public required decimal Amount { get; init; }
    public required string Description { get; init; }
    public OrderStatus Status { get; private set; } = OrderStatus.NEW;

    public void ApplyPayment(bool success)
    {
        // повторный результат оплаты не должен менять итоговый статус заказа
        if (Status == OrderStatus.NEW)
            Status = success ? OrderStatus.FINISHED : OrderStatus.CANCELLED;
    }
}
