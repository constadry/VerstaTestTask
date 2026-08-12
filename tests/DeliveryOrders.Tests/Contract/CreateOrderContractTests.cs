using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DeliveryOrders.Tests.Support;

namespace DeliveryOrders.Tests.Contract;

public sealed class CreateOrderContractTests : IClassFixture<DeliveryOrdersWebApplicationFactory>
{
    private readonly HttpClient _client;

    public CreateOrderContractTests(DeliveryOrdersWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task TC_ORD_001_PostValidOrder_ReturnsCreatedOrderWithLocation()
    {
        var pickupDate = GetTomorrowInMoscow().ToString("yyyy-MM-dd");
        var request = new
        {
            senderCity = "  Санкт-Петербург  ",
            senderAddress = " Невский проспект, 1 ",
            recipientCity = " Москва ",
            recipientAddress = " Тверская улица, 10 ",
            cargoWeightKg = 12.5m,
            pickupDate
        };

        using var response = await _client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Matches("^/api/orders/[0-9a-fA-F-]{36}$", response.Headers.Location!.OriginalString);

        await using var body = await response.Content.ReadAsStreamAsync();
        using var json = await JsonDocument.ParseAsync(body);
        var root = json.RootElement;

        var id = root.GetProperty("id").GetString();
        Assert.True(Guid.TryParse(id, out _));
        Assert.EndsWith(id, response.Headers.Location.OriginalString);

        Assert.StartsWith("ORD-", root.GetProperty("number").GetString());
        Assert.Equal("Санкт-Петербург", root.GetProperty("senderCity").GetString());
        Assert.Equal("Невский проспект, 1", root.GetProperty("senderAddress").GetString());
        Assert.Equal("Москва", root.GetProperty("recipientCity").GetString());
        Assert.Equal("Тверская улица, 10", root.GetProperty("recipientAddress").GetString());
        Assert.Equal(12.5m, root.GetProperty("cargoWeightKg").GetDecimal());
        Assert.Equal(pickupDate, root.GetProperty("pickupDate").GetString());
        Assert.True(DateTimeOffset.TryParse(root.GetProperty("createdAtUtc").GetString(), out var createdAt));
        Assert.Equal(TimeSpan.Zero, createdAt.Offset);
    }

    private static DateOnly GetTomorrowInMoscow()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Russian Standard Time");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).DateTime);
        return today.AddDays(1);
    }
}
