using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OMS.API.Data;
using OMS.Tests.Fixtures;
using Xunit;

namespace OMS.Tests.Integration;

public class OrderConcurrencyTests
    : IClassFixture<OmsWebApplicationFactory>
{
    private readonly OmsWebApplicationFactory _factory;

    public OrderConcurrencyTests(
        OmsWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ConcurrentOrders_ShouldPreventOverselling()
    {

        await _factory.InitializeDatabaseAsync();

        using var client = _factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing
                .WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost")
            });

        // Login
        var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                username = "admin",
                password = "Admin"
            });

        loginResponse.EnsureSuccessStatusCode();

        var loginResult =
            await loginResponse.Content.ReadFromJsonAsync<JsonElement>();

        var token = loginResult
            .GetProperty("data")
            .GetProperty("token")
            .GetString();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);



        var results = await Task.WhenAll(
            CreateOrderAsync(client, 1),
            CreateOrderAsync(client, 2)
        );


        // Hanya satu request berhasil
        Assert.Single(results.Where(
            x => x.StatusCode == HttpStatusCode.Created));

        // Satu request ditolak
        Assert.Single(results.Where(
            x => x.StatusCode == HttpStatusCode.UnprocessableEntity));

        // Verifikasi langsung ke database
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var product = await context.Products
            .AsNoTracking()
            .SingleAsync(x => x.Id == 1);

        var orderCount = await context.Orders.CountAsync();

        var totalOrdered = await context.OrderItems
            .Where(x => x.ProductId == 1)
            .SumAsync(x => x.Quantity);

        Assert.Equal(5, product.StockQuantity);
        Assert.Equal(1, orderCount);
        Assert.Equal(10, totalOrdered);
    }

    private static async Task<HttpResponseMessage> CreateOrderAsync(
        HttpClient client,
        int customerId)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/orders");

        request.Headers.Add(
            "Idempotency-Key",
            Guid.NewGuid().ToString());

        request.Content = JsonContent.Create(new
        {
            customerId = customerId,
            shippingAddress = "Jl. Asia Afrika, Bandung",
            items = new[]
            {
                new
                {
                    productId = 1,
                    quantity = 10
                }
            }
        });

        return await client.SendAsync(request);
    }
}