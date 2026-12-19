using Microsoft.EntityFrameworkCore;
using OrderService.Infrastructure;
using OrderService.Presentation;
using OrderService.UseCases;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

builder.Services.AddDbContextFactory<OrdersDb>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Orders")));
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<OrderUseCases>();
builder.Services.AddHostedService<PaymentWorker>();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrdersDb>();
    // при первом запуске создаём базу и таблицы по модели EF Core
    await db.Database.EnsureCreatedAsync();
}

app.MapOrderEndpoints();
app.Run();
