using Confluent.Kafka;

namespace DeliveryOrders.Web.Infrastructure.Messaging;

public static class MessagingServiceCollectionExtensions
{
    public static IServiceCollection AddDeliveryOrdersMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var options = KafkaOptions.FromConfiguration(configuration);

        services.Configure<KafkaOptions>(configuration.GetSection(KafkaOptions.SectionName));
        services.AddScoped<OutboxDispatcher>();

        if (options.Enabled)
        {
            services.AddSingleton<IProducer<string, string>>(_ =>
            {
                if (string.IsNullOrWhiteSpace(options.BootstrapServers))
                {
                    throw new InvalidOperationException(
                        $"Kafka is enabled but {KafkaOptions.BootstrapServersConfigurationKey} is empty.");
                }

                return new ProducerBuilder<string, string>(
                    new ProducerConfig
                    {
                        BootstrapServers = options.BootstrapServers,
                        EnableIdempotence = true,
                        Acks = Acks.All
                    }).Build();
            });
            services.AddSingleton<IOutboxMessageProducer, KafkaOutboxMessageProducer>();
        }
        else
        {
            services.AddSingleton<IOutboxMessageProducer, DisabledOutboxMessageProducer>();
        }

        services.AddHostedService<OutboxPublisherHostedService>();
        services.AddHostedService<KafkaTopicInitializerHostedService>();
        return services;
    }
}
