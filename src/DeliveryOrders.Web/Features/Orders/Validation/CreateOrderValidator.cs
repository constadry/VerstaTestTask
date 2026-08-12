using DeliveryOrders.Web.Features.Orders.Contracts;

namespace DeliveryOrders.Web.Features.Orders.Validation;

public static class CreateOrderValidator
{
    public static Dictionary<string, string[]> Validate(CreateOrderRequest request, DateTimeOffset nowUtc)
    {
        var errors = new Dictionary<string, string[]>();

        ValidateText(
            request.SenderCity,
            "senderCity",
            OrderFieldRules.CityMinLength,
            OrderFieldRules.CityMaxLength,
            "Укажите город отправителя.",
            errors);
        ValidateText(
            request.SenderAddress,
            "senderAddress",
            OrderFieldRules.AddressMinLength,
            OrderFieldRules.AddressMaxLength,
            "Укажите адрес отправителя.",
            errors);
        ValidateText(
            request.RecipientCity,
            "recipientCity",
            OrderFieldRules.CityMinLength,
            OrderFieldRules.CityMaxLength,
            "Укажите город получателя.",
            errors);
        ValidateText(
            request.RecipientAddress,
            "recipientAddress",
            OrderFieldRules.AddressMinLength,
            OrderFieldRules.AddressMaxLength,
            "Укажите адрес получателя.",
            errors);

        if (request.CargoWeightKg <= 0)
        {
            errors["cargoWeightKg"] = ["Вес груза должен быть больше 0 кг."];
        }
        else if (request.CargoWeightKg > OrderFieldRules.MaxCargoWeightKg)
        {
            errors["cargoWeightKg"] = ["Вес груза не должен превышать 99 999.999 кг."];
        }
        else if (decimal.Round(request.CargoWeightKg, OrderFieldRules.CargoWeightFractionDigits) != request.CargoWeightKg)
        {
            errors["cargoWeightKg"] = ["Вес груза должен иметь не больше 3 знаков после запятой."];
        }

        var todayInMoscow = GetTodayInMoscow(nowUtc);
        if (request.PickupDate == default)
        {
            errors["pickupDate"] = ["Укажите дату забора."];
        }
        else if (request.PickupDate < todayInMoscow)
        {
            errors["pickupDate"] = ["Дата забора не может быть в прошлом."];
        }

        return errors;
    }

    private static void ValidateText(
        string? value,
        string field,
        int minLength,
        int maxLength,
        string requiredMessage,
        Dictionary<string, string[]> errors)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            errors[field] = [requiredMessage];
            return;
        }

        if (trimmed.Length < minLength || trimmed.Length > maxLength)
        {
            errors[field] = [$"Поле должно содержать от {minLength} до {maxLength} символов."];
        }
    }

    private static DateOnly GetTodayInMoscow(DateTimeOffset nowUtc)
    {
        var zone = MoscowTimeZone.Get();
        var nowInMoscow = TimeZoneInfo.ConvertTime(nowUtc, zone);
        return DateOnly.FromDateTime(nowInMoscow.DateTime);
    }
}
