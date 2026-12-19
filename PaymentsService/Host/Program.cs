using Microsoft.EntityFrameworkCore;
using PaymentsService.Infrastructure;
using PaymentsService.Presentation;
using PaymentsService.UseCases;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<PaymentsDb>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Payments")));
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<PaymentUseCases>();
builder.Services.AddHostedService<PaymentWorker>();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaymentsDb>();
    // при первом запуске создаём базу и таблицы по модели EF Core
    await db.Database.EnsureCreatedAsync();
}

app.MapAccountEndpoints();
app.Run();
