using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.Extensions.Options;

namespace DeliveryOrders.Web.Infrastructure.Messaging;

public sealed class KafkaTopicInitializerHostedService(
    IOptions<KafkaOptions> options,
    ILogger<KafkaTopicInitializerHostedService> logger) : BackgroundService
{
    private const int TopicPartitionCount = 1;
    private const short TopicReplicationFactor = 1;
    private const int AdminSocketTimeoutMs = 5_000;
    private static readonly TimeSpan TopicCreationRetryDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan TopicCreationRequestTimeout = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(TopicCreationRetryDelay);
        do
        {
            if (await TryCreateTopicAsync(stoppingToken))
            {
                return;
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task<bool> TryCreateTopicAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var adminClient = new AdminClientBuilder(
                new AdminClientConfig
                {
                    BootstrapServers = options.Value.BootstrapServers,
                    SocketTimeoutMs = AdminSocketTimeoutMs
                }).Build();

            await adminClient.CreateTopicsAsync(
                [
                    new TopicSpecification
                    {
                        Name = options.Value.Topic,
                        NumPartitions = TopicPartitionCount,
                        ReplicationFactor = TopicReplicationFactor
                    }
                ],
                new CreateTopicsOptions
                {
                    RequestTimeout = TopicCreationRequestTimeout
                });

            logger.LogInformation("Kafka topic {Topic} was created.", options.Value.Topic);
            return true;
        }
        catch (CreateTopicsException exception) when (AllTopicsAlreadyExist(exception))
        {
            logger.LogInformation("Kafka topic {Topic} already exists.", options.Value.Topic);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Kafka topic {Topic} is not ready yet; initialization will be retried.", options.Value.Topic);
            return false;
        }
    }

    private static bool AllTopicsAlreadyExist(CreateTopicsException exception)
    {
        return exception.Results.Count > 0
            && exception.Results.All(result => result.Error.Code == ErrorCode.TopicAlreadyExists);
    }
}
