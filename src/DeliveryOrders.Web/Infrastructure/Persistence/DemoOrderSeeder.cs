using DeliveryOrders.Web.Features.Orders.Domain;
using DeliveryOrders.Web.Features.Orders.Validation;
using Microsoft.EntityFrameworkCore;

namespace DeliveryOrders.Web.Infrastructure.Persistence;

public static class DemoOrderSeeder
{
    public static async Task SeedAsync(
        DeliveryOrdersDbContext db,
        TimeProvider timeProvider,
        IHostEnvironment environment,
        SeedOptions options)
    {
        if (!options.DemoOrders)
        {
            return;
        }

        if (!environment.IsEnvironment("Demo"))
        {
            throw new InvalidOperationException("Demo order seed is allowed only in the Demo environment.");
        }

        if (await db.Orders.AnyAsync())
        {
            return;
        }

        var today = GetTodayInMoscow(timeProvider);
        var createdAtUtc = timeProvider.GetUtcNow();

        db.Orders.AddRange(
            Order.CreateWithNumber(
                "ORD-DEMO-001",
                "Санкт-Петербург",
                "Невский проспект, 1",
                "Москва",
                "Тверская улица, 10",
                12.5m,
                today.AddDays(1),
                createdAtUtc),
            Order.CreateWithNumber(
                "ORD-DEMO-002",
                "Казань",
                "Кремлёвская улица, 18",
                "Екатеринбург",
                "Проспект Ленина, 24",
                4.25m,
                today.AddDays(2),
                createdAtUtc),
            Order.CreateWithNumber(
                "ORD-DEMO-003",
                "Новосибирск",
                "Красный проспект, 50",
                "Пермь",
                "Комсомольский проспект, 34",
                28.75m,
                today.AddDays(3),
                createdAtUtc));

        await db.SaveChangesAsync();
    }

    private static DateOnly GetTodayInMoscow(TimeProvider timeProvider)
    {
        var zone = MoscowTimeZone.Get();
        var nowInMoscow = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), zone);
        return DateOnly.FromDateTime(nowInMoscow.DateTime);
    }
}
