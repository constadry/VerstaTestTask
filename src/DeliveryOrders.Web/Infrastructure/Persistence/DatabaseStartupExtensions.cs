using Microsoft.EntityFrameworkCore;

namespace DeliveryOrders.Web.Infrastructure.Persistence;

public static class DatabaseStartupExtensions
{
    private const int MaxAttempts = 30;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    public static async Task InitializeDeliveryOrdersDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DeliveryOrdersDbContext>();
        var timeProvider = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        var seedOptions = SeedOptions.FromConfiguration(app.Configuration);
        var logger = scope.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("DeliveryOrders.DatabaseStartup");

        if (UsesInMemory(db))
        {
            await db.Database.EnsureCreatedAsync();
        }
        else if (ShouldMigrate(app.Configuration, app.Environment))
        {
            await ExecuteWithRetryAsync(
                () => db.Database.MigrateAsync(),
                logger,
                "apply database migrations");
        }

        if (seedOptions.DemoOrders)
        {
            await ExecuteWithRetryAsync(
                () => DemoOrderSeeder.SeedAsync(db, timeProvider, app.Environment, seedOptions),
                logger,
                "seed demo orders");
        }
    }

    private static bool ShouldMigrate(IConfiguration configuration, IHostEnvironment environment)
    {
        var options = PersistenceOptions.FromConfiguration(configuration);

        return environment.IsDevelopment()
            || environment.IsEnvironment("Demo")
            || options.AutoMigrate;
    }

    private static bool UsesInMemory(DeliveryOrdersDbContext db)
    {
        return string.Equals(
            db.Database.ProviderName,
            "Microsoft.EntityFrameworkCore.InMemory",
            StringComparison.OrdinalIgnoreCase);
    }

    private static async Task ExecuteWithRetryAsync(
        Func<Task> action,
        ILogger logger,
        string operation)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await action();
                return;
            }
            catch (Exception exception) when (attempt < MaxAttempts)
            {
                logger.LogWarning(
                    exception,
                    "Failed to {Operation} on attempt {Attempt}/{MaxAttempts}. Retrying in {DelaySeconds} seconds.",
                    operation,
                    attempt,
                    MaxAttempts,
                    RetryDelay.TotalSeconds);

                await Task.Delay(RetryDelay);
            }
        }
    }
}
