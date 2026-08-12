namespace DeliveryOrders.Web.Infrastructure.Messaging;

public sealed record OrderCreatedV1(
    Guid EventId,
    DateTimeOffset OccurredAtUtc,
    Guid OrderId,
    string OrderNumber,
    DateOnly PickupDate,
    decimal CargoWeightKg);
