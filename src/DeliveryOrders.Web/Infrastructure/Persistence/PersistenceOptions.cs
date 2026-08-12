using Microsoft.Extensions.Configuration;

namespace DeliveryOrders.Web.Infrastructure.Persistence;

public enum PersistenceProvider
{
    Postgres,
    InMemory
}

public sealed class PersistenceOptions
{
    public const string SectionName = "Persistence";
    public const string DefaultInMemoryDatabaseName = "DeliveryOrdersTests";

    public PersistenceProvider Provider { get; init; } = PersistenceProvider.Postgres;

    public string InMemoryDatabaseName { get; init; } = DefaultInMemoryDatabaseName;

    public bool AutoMigrate { get; init; }

    public static PersistenceOptions FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);

        return new PersistenceOptions
        {
            Provider = ReadProvider(section),
            InMemoryDatabaseName = ReadOptionalString(
                section[nameof(InMemoryDatabaseName)],
                DefaultInMemoryDatabaseName),
            AutoMigrate = section.GetValue<bool>(nameof(AutoMigrate))
        };
    }

    private static PersistenceProvider ReadProvider(IConfiguration section)
    {
        var configuredProvider = section[nameof(Provider)];
        if (string.IsNullOrWhiteSpace(configuredProvider))
        {
            return PersistenceProvider.Postgres;
        }

        foreach (var providerName in Enum.GetNames<PersistenceProvider>())
        {
            if (string.Equals(configuredProvider, providerName, StringComparison.OrdinalIgnoreCase))
            {
                return Enum.Parse<PersistenceProvider>(providerName);
            }
        }

        throw new InvalidOperationException(
            $"Unsupported persistence provider '{configuredProvider}'. Supported providers: {string.Join(", ", Enum.GetNames<PersistenceProvider>())}.");
    }

    private static string ReadOptionalString(string? value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }
}
