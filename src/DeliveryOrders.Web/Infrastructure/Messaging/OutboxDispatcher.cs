using DeliveryOrders.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DeliveryOrders.Web.Infrastructure.Messaging;

public sealed class OutboxDispatcher(
    DeliveryOrdersDbContext db,
    IOutboxMessageProducer producer,
    TimeProvider timeProvider)
{
    private const int DispatchBatchSize = 10;

    public async Task<int> DispatchOnceAsync(CancellationToken cancellationToken)
    {
        var messages = await db.OutboxMessages
            .Where(message => message.ProcessedAtUtc == null)
            .OrderBy(message => message.OccurredAtUtc)
            .ThenBy(message => message.Id)
            .Take(DispatchBatchSize)
            .ToListAsync(cancellationToken);

        var processedCount = 0;
        foreach (var message in messages)
        {
            try
            {
                await producer.ProduceAsync(message, cancellationToken);
                message.MarkProcessed(timeProvider.GetUtcNow());
                processedCount++;
            }
            catch (Exception exception)
            {
                message.MarkFailed(exception.Message);
            }
        }

        if (messages.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return processedCount;
    }
}
