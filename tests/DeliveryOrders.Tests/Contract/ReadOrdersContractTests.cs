using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DeliveryOrders.Tests.Support;

namespace DeliveryOrders.Tests.Contract;

public sealed class ReadOrdersContractTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task TC_ORD_006_GetOrders_ReturnsNewestFirstPagedList()
    {
        await using var factory = new DeliveryOrdersWebApplicationFactory();
        var client = factory.CreateClient();

        var older = await CreateOrderAsync(client, "Санкт-Петербург", "Москва", 4.25m);
        await Task.Delay(20);
        var newer = await CreateOrderAsync(client, "Казань", "Екатеринбург", 8.75m);

        using var response = await client.GetAsync("/api/orders?page=1&pageSize=25");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<OrdersPage>(JsonOptions);
        Assert.NotNull(page);
        Assert.Equal(1, page.Page);
        Assert.Equal(25, page.PageSize);
        Assert.Equal(2, page.TotalCount);
        Assert.Equal([newer.Id, older.Id], page.Items.Select(x => x.Id).ToArray());
    }

    [Fact]
    public async Task TC_ORD_007_GetOrderById_ReturnsReadOnlyOrderAndProblemDetailsForUnknownId()
    {
        await using var factory = new DeliveryOrdersWebApplicationFactory();
        var client = factory.CreateClient();
        var created = await CreateOrderAsync(client, "Тула", "Воронеж", 1.125m);

        using var found = await client.GetAsync($"/api/orders/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        var order = await found.Content.ReadFromJsonAsync<OrderDto>(JsonOptions);
        Assert.NotNull(order);
        Assert.Equal(created.Id, order.Id);
        Assert.Equal(created.Number, order.Number);
        Assert.Equal(created.SenderCity, order.SenderCity);
        Assert.Equal(created.RecipientCity, order.RecipientCity);
        Assert.Equal(created.CargoWeightKg, order.CargoWeightKg);
        Assert.Equal(created.PickupDate, order.PickupDate);

        using var missing = await client.GetAsync($"/api/orders/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("application/problem+json", missing.Content.Headers.ContentType?.MediaType);
    }

    private static async Task<OrderDto> CreateOrderAsync(
        HttpClient client,
        string senderCity,
        string recipientCity,
        decimal cargoWeightKg)
    {
        var pickupDate = GetTomorrowInMoscow().ToString("yyyy-MM-dd");
        var request = new
        {
            senderCity,
            senderAddress = "Невский проспект, 1",
            recipientCity,
            recipientAddress = "Тверская улица, 10",
            cargoWeightKg,
            pickupDate
        };

        using var response = await client.PostAsJsonAsync("/api/orders", request);
        response.EnsureSuccessStatusCode();

        var order = await response.Content.ReadFromJsonAsync<OrderDto>(JsonOptions);
        Assert.NotNull(order);
        return order;
    }

    private static DateOnly GetTomorrowInMoscow()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Russian Standard Time");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).DateTime);
        return today.AddDays(1);
    }

    private sealed record OrdersPage(OrderDto[] Items, int Page, int PageSize, int TotalCount);

    private sealed record OrderDto(
        Guid Id,
        string Number,
        string SenderCity,
        string SenderAddress,
        string RecipientCity,
        string RecipientAddress,
        decimal CargoWeightKg,
        DateOnly PickupDate,
        DateTimeOffset CreatedAtUtc);
}
