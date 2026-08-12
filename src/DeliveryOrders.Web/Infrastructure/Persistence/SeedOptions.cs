using Microsoft.Extensions.Configuration;

namespace DeliveryOrders.Web.Infrastructure.Persistence;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool DemoOrders { get; init; }

    public static SeedOptions FromConfiguration(IConfiguration configuration)
    {
        return configuration.GetSection(SectionName).Get<SeedOptions>() ?? new SeedOptions();
    }
}
