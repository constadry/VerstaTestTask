using Microsoft.Extensions.Configuration;

namespace DeliveryOrders.Web.Infrastructure.Messaging;

public sealed class KafkaOptions
{
    public const string SectionName = "Kafka";
    public const string BootstrapServersConfigurationKey = $"{SectionName}:{nameof(BootstrapServers)}";

    public bool Enabled { get; init; }
    public string BootstrapServers { get; init; } = "";
    public string Topic { get; init; } = "orders.created.v1";
    public int PollIntervalSeconds { get; init; } = 5;

    public static KafkaOptions FromConfiguration(IConfiguration configuration)
    {
        return configuration.GetSection(SectionName).Get<KafkaOptions>() ?? new KafkaOptions();
    }
}
