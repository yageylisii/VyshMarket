using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrderService.UseCases;
using RabbitMQ.Client;

namespace OrderService.Infrastructure;

// публикует задания на оплату и получает результаты из RabbitMQ
public class PaymentWorker(IServiceScopeFactory scopes, IConfiguration config, ILogger<PaymentWorker> logger)
    : BackgroundService
{
    private const string Requests = "payment-requests";
    private const string Results = "payment-results";
    private static readonly JsonSerializerOptions Json = JsonSerializerOptions.Web;

    protected override async Task ExecuteAsync(CancellationToken token)
    {
        var factory = new ConnectionFactory
        {
            HostName = config["RabbitMQ:Host"] ?? "localhost",
            Port = config.GetValue("RabbitMQ:Port", 5672),
            UserName = config["RabbitMQ:User"] ?? "guest",
            Password = config["RabbitMQ:Password"] ?? "guest",
            AutomaticRecoveryEnabled = false
        };

        while (!token.IsCancellationRequested)
        {
            try
            {
                await using var connection = await factory.CreateConnectionAsync(token);
                // включаем подтверждения публикации и отслеживание каждого сообщения
                var options = new CreateChannelOptions(true, true);
                await using var channel = await connection.CreateChannelAsync(options, token);
                await channel.QueueDeclareAsync(Requests, true, false, false, cancellationToken: token);
                await channel.QueueDeclareAsync(Results, true, false, false, cancellationToken: token);

                while (!token.IsCancellationRequested)
                {
                    await PublishAsync(channel, token);
                    await ReceiveAsync(channel, token);
                    await Task.Delay(1000, token);
                }
            }
            catch (Exception error) when (!token.IsCancellationRequested)
            {
                logger.LogWarning(error, "Ошибка обмена с RabbitMQ. Повтор через 5 секунд");
                await Task.Delay(5000, token);
            }
        }
    }

    private async Task PublishAsync(IChannel channel, CancellationToken token)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDb>();
        var messages = await db.Outbox.OrderBy(message => message.OrderId).Take(50).ToListAsync(token);
        foreach (var message in messages)
        {
            var properties = new BasicProperties
            {
                Persistent = true,
                MessageId = message.OrderId.ToString(),
                ContentType = "application/json"
            };
            var body = JsonSerializer.SerializeToUtf8Bytes(message, Json);
            // удаляем запись из Outbox только после подтверждения публикации брокером
            await channel.BasicPublishAsync("", Requests, true, properties, body, token);
            db.Outbox.Remove(message);
            await db.SaveChangesAsync(token);
        }
    }

    private async Task ReceiveAsync(IChannel channel, CancellationToken token)
    {
        for (var i = 0; i < 50; i++)
        {
            var message = await channel.BasicGetAsync(Results, autoAck: false, token);
            if (message is null)
                return;

            PaymentResult result;
            try
            {
                result = JsonSerializer.Deserialize<PaymentResult>(message.Body.Span, Json)
                    ?? throw new JsonException("Пустой результат оплаты");
            }
            catch (JsonException error)
            {
                logger.LogWarning(error, "Некорректный результат оплаты");
                // повторная доставка сообщения с ошибкой формата приведёт к той же ошибке
                await channel.BasicRejectAsync(message.DeliveryTag, requeue: false, token);
                continue;
            }

            using var scope = scopes.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<OrderUseCases>();
            await service.ApplyPaymentAsync(result.OrderId, result.Success, token);
            // подтверждаем доставку после обработки, чтобы при сбое брокер мог выдать сообщение повторно
            await channel.BasicAckAsync(message.DeliveryTag, multiple: false, token);
        }
    }

    // результат оплаты, который сервис заказов сопоставляет с заказом по идентификатору
    private record PaymentResult
    {
        public required Guid OrderId { get; init; }
        public required bool Success { get; init; }
    }
}
