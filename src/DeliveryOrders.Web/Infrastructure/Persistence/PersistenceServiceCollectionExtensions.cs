using Microsoft.EntityFrameworkCore;

namespace DeliveryOrders.Web.Infrastructure.Persistence;

public static class PersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddDeliveryOrdersPersistence(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var options = PersistenceOptions.FromConfiguration(configuration);

        switch (options.Provider)
        {
            case PersistenceProvider.InMemory:
                if (!environment.IsEnvironment("Testing"))
                {
                    throw new InvalidOperationException("InMemory persistence is allowed only in Testing.");
                }

                services.AddDbContext<DeliveryOrdersDbContext>(dbContextOptions =>
                    dbContextOptions.UseInMemoryDatabase(options.InMemoryDatabaseName));
                return services;

            case PersistenceProvider.Postgres:
                var ordersConnectionString = configuration.GetConnectionString("OrdersDb");
                if (string.IsNullOrWhiteSpace(ordersConnectionString))
                {
                    throw new InvalidOperationException("ConnectionStrings:OrdersDb is required.");
                }

                services.AddDbContext<DeliveryOrdersDbContext>(dbContextOptions =>
                    dbContextOptions.UseNpgsql(ordersConnectionString));
                return services;

            default:
                throw new InvalidOperationException($"Unsupported persistence provider '{options.Provider}'.");
        }
    }
}
