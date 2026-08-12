using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Options;

namespace DeliveryOrders.Web.Infrastructure.Messaging;

public sealed class KafkaOutboxMessageProducer(
    IProducer<string, string> producer,
    IOptions<KafkaOptions> options) : IOutboxMessageProducer
{
    public async Task ProduceAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        if (message.Type != nameof(OrderCreatedV1))
        {
            throw new NotSupportedException($"Unsupported outbox message type '{message.Type}'.");
        }

        var key = GetOrderIdKey(message.Payload);
        await producer.ProduceAsync(
            options.Value.Topic,
            new Message<string, string>
            {
                Key = key,
                Value = message.Payload,
                Headers =
                [
                    new Header("event-type", Encoding.UTF8.GetBytes(message.Type)),
                    new Header("event-id", Encoding.UTF8.GetBytes(message.Id.ToString("D")))
                ]
            },
            cancellationToken);
    }

    private static string GetOrderIdKey(string payload)
    {
        using var document = JsonDocument.Parse(payload);
        return document.RootElement.GetProperty("orderId").GetGuid().ToString("D");
    }
}
