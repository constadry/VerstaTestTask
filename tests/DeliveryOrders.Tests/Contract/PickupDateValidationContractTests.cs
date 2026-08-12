using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DeliveryOrders.Tests.Support;

namespace DeliveryOrders.Tests.Contract;

public sealed class PickupDateValidationContractTests
{
    [Fact]
    public async Task TC_ORD_004_PostPickupDate_UsesMoscowTodayFromInjectedTimeProvider()
    {
        var fixedUtcNow = new DateTimeOffset(2029, 03, 14, 21, 30, 00, TimeSpan.Zero);
        var moscowToday = new DateOnly(2029, 03, 15);

        using var factory = new DeliveryOrdersWebApplicationFactory(new FrozenTimeProvider(fixedUtcNow));
        using var client = factory.CreateClient();

        var todayRequest = ValidCreateOrderRequest(moscowToday);
        using var todayResponse = await client.PostAsJsonAsync("/api/orders", todayRequest);

        Assert.Equal(HttpStatusCode.Created, todayResponse.StatusCode);

        var yesterdayRequest = ValidCreateOrderRequest(moscowToday.AddDays(-1));
        using var yesterdayResponse = await client.PostAsJsonAsync("/api/orders", yesterdayRequest);

        Assert.Equal(HttpStatusCode.BadRequest, yesterdayResponse.StatusCode);
        Assert.Equal("application/problem+json", yesterdayResponse.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await yesterdayResponse.Content.ReadAsStringAsync());
        AssertFieldError(body.RootElement.GetProperty("errors"), "pickupDate");
    }

    private static Dictionary<string, object> ValidCreateOrderRequest(DateOnly pickupDate)
    {
        return new Dictionary<string, object>
        {
            ["senderCity"] = "Санкт-Петербург",
            ["senderAddress"] = "Невский проспект, 1",
            ["recipientCity"] = "Москва",
            ["recipientAddress"] = "Тверская улица, 10",
            ["cargoWeightKg"] = 12.5m,
            ["pickupDate"] = pickupDate.ToString("yyyy-MM-dd")
        };
    }

    private static void AssertFieldError(JsonElement errors, string field)
    {
        Assert.True(errors.TryGetProperty(field, out var fieldErrors), $"Expected validation error for {field}.");
        Assert.True(fieldErrors.GetArrayLength() > 0, $"Expected at least one validation error for {field}.");
    }

    private sealed class FrozenTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FrozenTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }
}
