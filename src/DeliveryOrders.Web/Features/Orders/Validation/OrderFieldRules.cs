namespace DeliveryOrders.Web.Features.Orders.Validation;

public static class OrderFieldRules
{
    public const int OrderNumberMaxLength = 40;
    public const int CityMinLength = 2;
    public const int CityMaxLength = 100;
    public const int AddressMinLength = 5;
    public const int AddressMaxLength = 250;
    public const int CargoWeightFractionDigits = 3;
    public const decimal MaxCargoWeightKg = 99_999.999m;
    public const string CargoWeightColumnType = "numeric(10,3)";
}
