namespace DeliveryOrders.Web.Infrastructure.Messaging;

public sealed class DisabledOutboxMessageProducer : IOutboxMessageProducer
{
    public Task ProduceAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        throw new InvalidOperationException("Kafka publishing is disabled by configuration.");
    }
}
