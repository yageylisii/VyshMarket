using ApiGateway.Infrastructure;

namespace ApiGateway.Presentation;

// направляет запросы по заказам и счетам в соответствующие сервисы
public static class GatewayEndpoints
{
    public static void MapGatewayRoutes(this WebApplication app, Uri orderService, Uri paymentsService)
    {
        app.MapPost("/orders", (HttpContext context, HttpForwarder forwarder) =>
            forwarder.ForwardAsync(context, orderService));

        app.MapGet("/orders", (HttpContext context, HttpForwarder forwarder) =>
            forwarder.ForwardAsync(context, orderService));

        app.MapGet("/orders/{id}", (HttpContext context, HttpForwarder forwarder) =>
            forwarder.ForwardAsync(context, orderService));

        app.MapPost("/accounts", (HttpContext context, HttpForwarder forwarder) =>
            forwarder.ForwardAsync(context, paymentsService));

        app.MapPost("/accounts/topup", (HttpContext context, HttpForwarder forwarder) =>
            forwarder.ForwardAsync(context, paymentsService));

        app.MapGet("/accounts/balance", (HttpContext context, HttpForwarder forwarder) =>
            forwarder.ForwardAsync(context, paymentsService));
    }
}
