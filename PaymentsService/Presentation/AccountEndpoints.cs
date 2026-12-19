using PaymentsService.UseCases;

namespace PaymentsService.Presentation;

// сумма пополнения из тела HTTP-запроса
public record TopUpRequest(decimal Amount);

// принимает HTTP-запросы на создание счёта, пополнение и просмотр баланса
public static class AccountEndpoints
{
    public static void MapAccountEndpoints(this WebApplication app)
    {
        var accounts = app.MapGroup("/accounts");
        accounts.AddEndpointFilter(async (context, next) =>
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

        accounts.MapPost("", async (HttpContext context, PaymentUseCases service, CancellationToken token) =>
        {
            var userId = UserId(context);
            if (!await service.CreateAsync(userId, token))
                return Results.Conflict("Счёт уже существует.");

            return Results.Created("/accounts/balance", new { userId, balance = 0m });
        });

        accounts.MapGet("/balance", async (HttpContext context, PaymentUseCases service, CancellationToken token) =>
        {
            var account = await service.GetAsync(UserId(context), token);
            return account is null ? Results.NotFound() : Results.Ok(account);
        });

        accounts.MapPost("/topup", async (HttpContext context, TopUpRequest request, PaymentUseCases service, CancellationToken token) =>
        {
            try
            {
                var account = await service.TopUpAsync(UserId(context), request.Amount, token);
                return account is null ? Results.NotFound() : Results.Ok(account);
            }
            catch (ArgumentOutOfRangeException)
            {
                return Results.BadRequest("Проверь сумму пополнения. Допустимы положительные суммы с точностью до копеек в пределах лимита баланса.");
            }
        });
    }

    private static string UserId(HttpContext context) => (string)context.Items["user_id"]!;
}
