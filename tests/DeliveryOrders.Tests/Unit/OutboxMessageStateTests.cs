using System.Reflection;
using DeliveryOrders.Web.Features.Orders.Domain;
using DeliveryOrders.Web.Infrastructure.Messaging;

namespace DeliveryOrders.Tests.Unit;

public sealed class OutboxMessageStateTests
{
    [Fact]
    public void TC_OUT_002_OutboxMessage_StateChangesOnlyAfterAckOrFailure()
    {
        var occurredAtUtc = new DateTimeOffset(2029, 3, 15, 9, 0, 0, TimeSpan.Zero);
        var processedAtUtc = occurredAtUtc.AddMinutes(1);

        var processed = CreateMessage(occurredAtUtc);
        InvokePublicMethod(processed, "MarkProcessed", processedAtUtc);

        Assert.Equal(processedAtUtc, processed.ProcessedAtUtc);
        Assert.Equal(0, processed.Attempts);
        Assert.Null(processed.LastError);

        var failed = CreateMessage(occurredAtUtc);
        InvokePublicMethod(failed, "MarkFailed", "Kafka broker unavailable");
        InvokePublicMethod(failed, "MarkFailed", "Kafka broker unavailable again");

        Assert.Null(failed.ProcessedAtUtc);
        Assert.Equal(2, failed.Attempts);
        Assert.Equal("Kafka broker unavailable again", failed.LastError);
    }

    private static OutboxMessage CreateMessage(DateTimeOffset occurredAtUtc)
    {
        var order = Order.CreateWithNumber(
            "ORD-TEST-001",
            "Санкт-Петербург",
            "Невский проспект, 1",
            "Москва",
            "Тверская улица, 10",
            12.5m,
            DateOnly.FromDateTime(occurredAtUtc.Date).AddDays(1),
            occurredAtUtc);

        return OutboxMessage.CreateOrderCreated(order, occurredAtUtc);
    }

    private static void InvokePublicMethod(object target, string methodName, params object[] arguments)
    {
        var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
        Assert.True(method is not null, $"Expected public {target.GetType().Name}.{methodName} method.");
        method.Invoke(target, arguments);
    }
}
