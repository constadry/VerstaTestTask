using System.Reflection;
using DeliveryOrders.Web.Features.Orders.Domain;
using DeliveryOrders.Web.Infrastructure.Messaging;
using DeliveryOrders.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DeliveryOrders.Tests.Unit;

public sealed class OutboxDispatcherTests
{
    [Fact]
    public async Task TC_OUT_002_DispatchOnce_MarksProcessedOnlyAfterProducerAck()
    {
        var occurredAtUtc = new DateTimeOffset(2029, 3, 15, 9, 0, 0, TimeSpan.Zero);
        var processedAtUtc = occurredAtUtc.AddMinutes(1);
        var dispatcherType = RequireType("DeliveryOrders.Web.Infrastructure.Messaging.OutboxDispatcher");
        var producerType = RequireType("DeliveryOrders.Web.Infrastructure.Messaging.IOutboxMessageProducer");

        await using var ackDb = CreateDbContext();
        var ackMessage = CreateMessage(occurredAtUtc, "ORD-ACK-001");
        ackDb.OutboxMessages.Add(ackMessage);
        await ackDb.SaveChangesAsync();

        var ackProducer = ProducerProxy.Create(producerType);
        var ackDispatcher = CreateDispatcher(dispatcherType, producerType, ackDb, ackProducer, processedAtUtc);

        var processedCount = await InvokeDispatchOnceAsync(ackDispatcher);

        Assert.Equal(1, processedCount);
        Assert.Equal(processedAtUtc, ackMessage.ProcessedAtUtc);
        Assert.Equal(0, ackMessage.Attempts);
        Assert.Null(ackMessage.LastError);
        Assert.Equal([ackMessage.Id], ackProducer.Produced.Select(message => message.Id).ToArray());

        await using var failedDb = CreateDbContext();
        var failedMessage = CreateMessage(occurredAtUtc, "ORD-FAIL-001");
        failedDb.OutboxMessages.Add(failedMessage);
        await failedDb.SaveChangesAsync();

        var failedProducer = ProducerProxy.Create(producerType);
        failedProducer.ThrowOnProduce = true;
        var failedDispatcher = CreateDispatcher(dispatcherType, producerType, failedDb, failedProducer, processedAtUtc);

        var failedProcessedCount = await InvokeDispatchOnceAsync(failedDispatcher);

        Assert.Equal(0, failedProcessedCount);
        Assert.Null(failedMessage.ProcessedAtUtc);
        Assert.Equal(1, failedMessage.Attempts);
        Assert.Contains("Kafka broker unavailable", failedMessage.LastError);
    }

    private static DeliveryOrdersDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<DeliveryOrdersDbContext>()
            .UseInMemoryDatabase($"OutboxDispatcherTests_{Guid.NewGuid():N}")
            .Options;

        return new DeliveryOrdersDbContext(options);
    }

    private static OutboxMessage CreateMessage(DateTimeOffset occurredAtUtc, string orderNumber)
    {
        var order = Order.CreateWithNumber(
            orderNumber,
            "Санкт-Петербург",
            "Невский проспект, 1",
            "Москва",
            "Тверская улица, 10",
            12.5m,
            DateOnly.FromDateTime(occurredAtUtc.Date).AddDays(1),
            occurredAtUtc);

        return OutboxMessage.CreateOrderCreated(order, occurredAtUtc);
    }

    private static Type RequireType(string fullName)
    {
        var type = typeof(OutboxMessage).Assembly.GetType(fullName);
        Assert.True(type is not null, $"Expected production type {fullName}.");
        return type;
    }

    private static object CreateDispatcher(
        Type dispatcherType,
        Type producerType,
        DeliveryOrdersDbContext db,
        object producer,
        DateTimeOffset nowUtc)
    {
        var constructor = dispatcherType.GetConstructor([typeof(DeliveryOrdersDbContext), producerType, typeof(TimeProvider)]);
        Assert.True(constructor is not null, "Expected OutboxDispatcher(DeliveryOrdersDbContext, IOutboxMessageProducer, TimeProvider).");
        return constructor.Invoke([db, producer, new FrozenTimeProvider(nowUtc)]);
    }

    private static async Task<int> InvokeDispatchOnceAsync(object dispatcher)
    {
        var method = dispatcher.GetType().GetMethod("DispatchOnceAsync", [typeof(CancellationToken)]);
        Assert.True(method is not null, "Expected public OutboxDispatcher.DispatchOnceAsync(CancellationToken).");

        var task = Assert.IsAssignableFrom<Task<int>>(method.Invoke(dispatcher, [CancellationToken.None]));
        return await task;
    }

    private sealed class FrozenTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private class ProducerProxy : DispatchProxy
    {
        public List<OutboxMessage> Produced { get; } = [];
        public bool ThrowOnProduce { get; set; }

        public static ProducerProxy Create(Type producerType)
        {
            var create = typeof(DispatchProxy)
                .GetMethods(BindingFlags.Static | BindingFlags.Public)
                .Single(method => method.Name == nameof(Create) && method.IsGenericMethodDefinition);

            return (ProducerProxy)create
                .MakeGenericMethod(producerType, typeof(ProducerProxy))
                .Invoke(null, null)!;
        }

        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name != "ProduceAsync")
            {
                throw new NotSupportedException($"Unexpected producer method {targetMethod?.Name}.");
            }

            Produced.Add(Assert.IsType<OutboxMessage>(args![0]));

            return ThrowOnProduce
                ? Task.FromException(new InvalidOperationException("Kafka broker unavailable."))
                : Task.CompletedTask;
        }
    }
}
