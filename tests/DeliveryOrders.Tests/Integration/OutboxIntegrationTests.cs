using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using DeliveryOrders.Tests.Support;
using DeliveryOrders.Web.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace DeliveryOrders.Tests.Integration;

public sealed class OutboxIntegrationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task TC_OUT_001_PostOrder_PersistsOrderCreatedOutboxMessage()
    {
        await using var factory = new DeliveryOrdersWebApplicationFactory();
        var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/orders",
            new
            {
                senderCity = "Санкт-Петербург",
                senderAddress = "Невский проспект, 1",
                recipientCity = "Москва",
                recipientAddress = "Тверская улица, 10",
                cargoWeightKg = 12.5m,
                pickupDate = GetTomorrowInMoscow().ToString("yyyy-MM-dd")
            });

        response.EnsureSuccessStatusCode();
        var order = await response.Content.ReadFromJsonAsync<OrderDto>(JsonOptions);
        Assert.NotNull(order);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DeliveryOrdersDbContext>();
        var messages = QueryOutboxMessages(db);
        var message = Assert.Single(messages);

        Assert.NotEqual(Guid.Empty, ReadRequiredProperty<Guid>(message, "Id"));
        Assert.Equal("OrderCreatedV1", ReadRequiredProperty<string>(message, "Type"));
        Assert.Equal(0, ReadRequiredProperty<int>(message, "Attempts"));
        Assert.Null(ReadRawProperty(message, "ProcessedAtUtc"));
        Assert.Null(ReadRawProperty(message, "LastError"));

        using var payload = JsonDocument.Parse(ReadRequiredProperty<string>(message, "Payload"));
        var root = payload.RootElement;
        AssertPayloadFields(root);
        Assert.Equal(ReadRequiredProperty<Guid>(message, "Id"), root.GetProperty("eventId").GetGuid());
        Assert.Equal(ReadRequiredProperty<DateTimeOffset>(message, "OccurredAtUtc"), root.GetProperty("occurredAtUtc").GetDateTimeOffset());
        Assert.Equal(order.Id, root.GetProperty("orderId").GetGuid());
        Assert.Equal(order.Number, root.GetProperty("orderNumber").GetString());
        Assert.Equal(order.PickupDate, DateOnly.Parse(root.GetProperty("pickupDate").GetString()!));
        Assert.Equal(order.CargoWeightKg, root.GetProperty("cargoWeightKg").GetDecimal());
    }

    private static IReadOnlyList<object> QueryOutboxMessages(DeliveryOrdersDbContext db)
    {
        var property = typeof(DeliveryOrdersDbContext).GetProperty("OutboxMessages", BindingFlags.Instance | BindingFlags.Public);
        Assert.True(property is not null, "Expected DeliveryOrdersDbContext to expose OutboxMessages for the transactional outbox.");

        var query = Assert.IsAssignableFrom<IQueryable>(property.GetValue(db));
        return query.Cast<object>().ToArray();
    }

    private static T ReadRequiredProperty<T>(object instance, string propertyName)
    {
        var property = instance.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.True(property is not null, $"Expected {instance.GetType().Name}.{propertyName} to be public.");

        var value = property.GetValue(instance);
        Assert.NotNull(value);
        return Assert.IsType<T>(value);
    }

    private static object? ReadRawProperty(object instance, string propertyName)
    {
        var property = instance.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.True(property is not null, $"Expected {instance.GetType().Name}.{propertyName} to be public.");

        return property.GetValue(instance);
    }

    private static void AssertPayloadFields(JsonElement payload)
    {
        var actualFields = payload.EnumerateObject()
            .Select(property => property.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            [
                "cargoWeightKg",
                "eventId",
                "occurredAtUtc",
                "orderId",
                "orderNumber",
                "pickupDate"
            ],
            actualFields);
    }

    private static DateOnly GetTomorrowInMoscow()
    {
        var zone = GetMoscowTimeZone();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).DateTime);
        return today.AddDays(1);
    }

    private static TimeZoneInfo GetMoscowTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Moscow");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Russian Standard Time");
        }
    }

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
