using OrderService.UseCases;

namespace OrderService.Presentation;

// данные для создания заказа, которые клиент передаёт в теле запроса
public record CreateOrderRequest(decimal Amount, string? Description);

// принимает HTTP-запросы на создание и просмотр заказов пользователя
public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this WebApplication app)
    {
        var orders = app.MapGroup("/orders");
        orders.AddEndpointFilter(async (context, next) =>
        {
            var request = context.HttpContext.Request;
            // сначала ищем user_id в строке запроса, затем в заголовке
            var userId = request.Query["user_id"].ToString();
            if (string.IsNullOrWhiteSpace(userId))
                userId = request.Headers["user_id"].ToString();

            if (string.IsNullOrWhiteSpace(userId))
                return Results.BadRequest("Укажи user_id в параметрах запроса или заголовке.");

            context.HttpContext.Items["user_id"] = userId;
            return await next(context);
        });

        orders.MapPost("", async (HttpContext context, CreateOrderRequest request, OrderUseCases service, CancellationToken token) =>
        {
            if (request.Amount <= 0 || decimal.Round(request.Amount, 2) != request.Amount)
                return Results.BadRequest("Сумма должна быть положительной, максимум два знака после запятой.");

            var order = await service.CreateAsync(UserId(context), request.Amount, request.Description ?? "", token);
            return Results.Created($"/orders/{order.Id}", order);
        });

        orders.MapGet("", (HttpContext context, OrderUseCases service, CancellationToken token) =>
            service.ListAsync(UserId(context), token));

        orders.MapGet("/{id:guid}", async (Guid id, HttpContext context, OrderUseCases service, CancellationToken token) =>
        {
            var order = await service.GetAsync(UserId(context), id, token);
            return order is null ? Results.NotFound() : Results.Ok(order);
        });
    }

    private static string UserId(HttpContext context) => (string)context.Items["user_id"]!;
}
