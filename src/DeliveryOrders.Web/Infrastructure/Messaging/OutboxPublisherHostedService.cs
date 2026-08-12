using Microsoft.Extensions.Options;

namespace DeliveryOrders.Web.Infrastructure.Messaging;

public sealed class OutboxPublisherHostedService(
    IServiceScopeFactory scopeFactory,
    IOptions<KafkaOptions> options,
    ILogger<OutboxPublisherHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            logger.LogInformation("Kafka publishing is disabled; outbox dispatcher will not run.");
            return;
        }

        using var timer = new PeriodicTimer(GetPollInterval());

        await DispatchSafelyAsync(stoppingToken);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await DispatchSafelyAsync(stoppingToken);
        }
    }

    private async Task DispatchSafelyAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var dispatcher = scope.ServiceProvider.GetRequiredService<OutboxDispatcher>();
            var processed = await dispatcher.DispatchOnceAsync(cancellationToken);
            if (processed > 0)
            {
                logger.LogInformation("Published {ProcessedCount} outbox messages to Kafka.", processed);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Outbox dispatch cycle failed.");
        }
    }

    private TimeSpan GetPollInterval()
    {
        var seconds = Math.Max(1, options.Value.PollIntervalSeconds);
        return TimeSpan.FromSeconds(seconds);
    }
}
