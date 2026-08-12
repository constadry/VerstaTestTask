using DeliveryOrders.Web.Features.Orders.Domain;

namespace DeliveryOrders.Web.Features.Orders.Contracts;

public sealed record OrderResponse(
    Guid Id,
    string Number,
    string SenderCity,
    string SenderAddress,
    string RecipientCity,
    string RecipientAddress,
    decimal CargoWeightKg,
    DateOnly PickupDate,
    DateTimeOffset CreatedAtUtc)
{
    public static OrderResponse FromOrder(Order order)
    {
        return new OrderResponse(
            order.Id,
            order.Number,
            order.SenderCity,
            order.SenderAddress,
            order.RecipientCity,
            order.RecipientAddress,
            order.CargoWeightKg,
            order.PickupDate,
            order.CreatedAtUtc);
    }
}
