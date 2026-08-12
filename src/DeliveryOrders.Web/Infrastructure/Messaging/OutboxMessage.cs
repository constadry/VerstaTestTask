using System.Text.Json;
using DeliveryOrders.Web.Features.Orders.Domain;

namespace DeliveryOrders.Web.Infrastructure.Messaging;

public sealed class OutboxMessage
{
    private const int MaxLastErrorLength = 2_000;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private OutboxMessage()
    {
    }

    public Guid Id { get; private set; }
    public string Type { get; private set; } = "";
    public string Payload { get; private set; } = "";
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public DateTimeOffset? ProcessedAtUtc { get; private set; }
    public int Attempts { get; private set; }
    public string? LastError { get; private set; }

    public static OutboxMessage CreateOrderCreated(Order order, DateTimeOffset occurredAtUtc)
    {
        var eventId = Guid.CreateVersion7(occurredAtUtc);
        var payload = new OrderCreatedV1(
            eventId,
            occurredAtUtc,
            order.Id,
            order.Number,
            order.PickupDate,
            order.CargoWeightKg);

        return new OutboxMessage
        {
            Id = eventId,
            Type = nameof(OrderCreatedV1),
            Payload = JsonSerializer.Serialize(payload, JsonOptions),
            OccurredAtUtc = occurredAtUtc,
            ProcessedAtUtc = null,
            Attempts = 0,
            LastError = null
        };
    }

    public void MarkProcessed(DateTimeOffset processedAtUtc)
    {
        ProcessedAtUtc = processedAtUtc;
        LastError = null;
    }

    public void MarkFailed(string error)
    {
        Attempts++;
        LastError = NormalizeError(error);
    }

    private static string NormalizeError(string error)
    {
        var trimmed = error.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return "Kafka publish failed.";
        }

        return trimmed.Length <= MaxLastErrorLength ? trimmed : trimmed[..MaxLastErrorLength];
    }
}
