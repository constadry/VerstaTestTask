namespace DeliveryOrders.Web.Infrastructure.Messaging;

public interface IOutboxMessageProducer
{
    Task ProduceAsync(OutboxMessage message, CancellationToken cancellationToken);
}
