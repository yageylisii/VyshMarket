using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace VyshMarket.Tests;

// проверяем покупку через запущенный шлюз и оба микросервиса
public class CheckoutTests
{
    [Fact]
    [Trait("Category", "E2E")]
    public async Task Checkout_FinishesOrderAndDebitsAccount()
    {
        using var client = new HttpClient { BaseAddress = new Uri("http://localhost:5059") };
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var token = timeout.Token;
        var user = $"?user_id=test-{Guid.NewGuid()}";

        using var account = await client.PostAsync("/accounts" + user, null, token);
        Assert.Equal(HttpStatusCode.Created, account.StatusCode);

        using var topUp = await client.PostAsJsonAsync("/accounts/topup" + user, new { amount = 1000m }, token);
        topUp.EnsureSuccessStatusCode();

        var purchase = new { amount = 450.50m, description = "Кружка" };
        using var response = await client.PostAsJsonAsync("/orders" + user, purchase, token);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<JsonElement>(token);
        var id = order.GetProperty("id").GetGuid();
        Assert.Equal("NEW", order.GetProperty("status").GetString());

        // оплата проходит через RabbitMQ, поэтому ждём смены статуса
        string? status;
        do
        {
            await Task.Delay(300, token);
            var current = await client.GetFromJsonAsync<JsonElement>($"/orders/{id}{user}", token);
            status = current.GetProperty("status").GetString();
        } while (status == "NEW");

        Assert.Equal("FINISHED", status);
        var orders = await client.GetFromJsonAsync<JsonElement[]>("/orders" + user, token);
        Assert.Equal(id, Assert.Single(orders!).GetProperty("id").GetGuid());

        var balance = await client.GetFromJsonAsync<JsonElement>("/accounts/balance" + user, token);
        Assert.Equal(549.50m, balance.GetProperty("balance").GetDecimal());
    }
}
