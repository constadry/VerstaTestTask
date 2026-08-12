namespace DeliveryOrders.Web.Features.Orders.Validation;

public static class MoscowTimeZone
{
    public static TimeZoneInfo Get()
    {
        foreach (var id in new[] { "Europe/Moscow", "Russian Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        throw new InvalidOperationException("Moscow time zone is not available on this system.");
    }
}
