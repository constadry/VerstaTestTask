namespace DeliveryOrders.Web.Features.Orders.Domain;

public sealed class Order
{
    private Order()
    {
    }

    public Guid Id { get; private set; }
    public string Number { get; private set; } = "";
    public string SenderCity { get; private set; } = "";
    public string SenderAddress { get; private set; } = "";
    public string RecipientCity { get; private set; } = "";
    public string RecipientAddress { get; private set; } = "";
    public decimal CargoWeightKg { get; private set; }
    public DateOnly PickupDate { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static Order Create(
        string senderCity,
        string senderAddress,
        string recipientCity,
        string recipientAddress,
        decimal cargoWeightKg,
        DateOnly pickupDate,
        DateTimeOffset createdAtUtc)
    {
        return CreateWithNumber(
            OrderNumberGenerator.New(createdAtUtc),
            senderCity,
            senderAddress,
            recipientCity,
            recipientAddress,
            cargoWeightKg,
            pickupDate,
            createdAtUtc);
    }

    public static Order CreateWithNumber(
        string number,
        string senderCity,
        string senderAddress,
        string recipientCity,
        string recipientAddress,
        decimal cargoWeightKg,
        DateOnly pickupDate,
        DateTimeOffset createdAtUtc)
    {
        var id = Guid.CreateVersion7(createdAtUtc);

        return new Order
        {
            Id = id,
            Number = number,
            SenderCity = senderCity,
            SenderAddress = senderAddress,
            RecipientCity = recipientCity,
            RecipientAddress = recipientAddress,
            CargoWeightKg = cargoWeightKg,
            PickupDate = pickupDate,
            CreatedAtUtc = createdAtUtc
        };
    }
}
