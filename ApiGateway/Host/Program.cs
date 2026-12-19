using ApiGateway.Infrastructure;
using ApiGateway.Presentation;

var builder = WebApplication.CreateBuilder(args);

// получение адресов микросервисов (берем из appsettings)
var orderService = new Uri(builder.Configuration["Services:OrderService"]!);
var paymentsService = new Uri(builder.Configuration["Services:PaymentsService"]!);

// регистрация зависимостей
builder.Services.AddHttpClient<HttpForwarder>()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        // передаём клиенту перенаправления сервиса и не сохраняем cookies между запросами пользователей
        AllowAutoRedirect = false,
        UseCookies = false
    });

var app = builder.Build();

app.MapGet("/swagger/openapi.yaml", () =>
    Results.File(Path.Combine(app.Environment.ContentRootPath, "openapi.yaml"), "application/yaml"));
app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/openapi.yaml", "ВышМаркет"));

app.MapGatewayRoutes(orderService, paymentsService);

app.Run();
