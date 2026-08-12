using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DeliveryOrders.Tests.Support;

namespace DeliveryOrders.Tests.Contract;

public sealed class CreateOrderValidationContractTests : IClassFixture<DeliveryOrdersWebApplicationFactory>
{
    private readonly HttpClient _client;

    public CreateOrderValidationContractTests(DeliveryOrdersWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task TC_ORD_002_PostMissingRequiredFields_ReturnsProblemDetailsForEveryField()
    {
        using var response = await _client.PostAsJsonAsync(
            "/api/orders",
            new
            {
                senderCity = "   ",
                senderAddress = "",
                recipientCity = " ",
                recipientAddress = ""
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = body.RootElement.GetProperty("errors");

        AssertFieldError(errors, "senderCity");
        AssertFieldError(errors, "senderAddress");
        AssertFieldError(errors, "recipientCity");
        AssertFieldError(errors, "recipientAddress");
        AssertFieldError(errors, "cargoWeightKg");

        var pickupDateError = AssertFieldError(errors, "pickupDate");
        Assert.Contains("укажите", pickupDateError, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("senderCity", "А")]
    [InlineData("senderAddress", "дом")]
    [InlineData("recipientCity", "Б")]
    [InlineData("recipientAddress", "дом")]
    [InlineData("cargoWeightKg", 0)]
    [InlineData("cargoWeightKg", -1)]
    [InlineData("cargoWeightKg", 100000)]
    [InlineData("cargoWeightKg", 12.1234)]
    public async Task TC_ORD_003_PostInvalidBoundaryValue_ReturnsFieldProblem(
        string field,
        object invalidValue)
    {
        var request = ValidCreateOrderRequest();
        request[field] = invalidValue;

        using var response = await _client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        AssertFieldError(body.RootElement.GetProperty("errors"), field);
    }

    private static Dictionary<string, object> ValidCreateOrderRequest()
    {
        return new Dictionary<string, object>
        {
            ["senderCity"] = "Санкт-Петербург",
            ["senderAddress"] = "Невский проспект, 1",
            ["recipientCity"] = "Москва",
            ["recipientAddress"] = "Тверская улица, 10",
            ["cargoWeightKg"] = 12.5m,
            ["pickupDate"] = GetTomorrowInMoscow().ToString("yyyy-MM-dd")
        };
    }

    private static string AssertFieldError(JsonElement errors, string field)
    {
        Assert.True(errors.TryGetProperty(field, out var fieldErrors), $"Expected validation error for {field}.");
        Assert.True(fieldErrors.GetArrayLength() > 0, $"Expected at least one validation error for {field}.");
        return fieldErrors[0].GetString() ?? "";
    }

    private static DateOnly GetTomorrowInMoscow()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Russian Standard Time");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).DateTime);
        return today.AddDays(1);
    }
}
