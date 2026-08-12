using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DeliveryOrders.Tests.Support;

public sealed class DeliveryOrdersWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"DeliveryOrdersTests_{Guid.NewGuid():N}";
    private readonly TimeProvider? _timeProvider;

    public DeliveryOrdersWebApplicationFactory()
    {
        ConfigureEnvironment();
    }

    internal DeliveryOrdersWebApplicationFactory(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
        ConfigureEnvironment();
    }

    private void ConfigureEnvironment()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
        Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", "Testing");
        Environment.SetEnvironmentVariable("Persistence__Provider", "InMemory");
        Environment.SetEnvironmentVariable("Persistence__InMemoryDatabaseName", _databaseName);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Persistence:Provider"] = "InMemory",
                ["Persistence:InMemoryDatabaseName"] = _databaseName
            });
        });

        if (_timeProvider is not null)
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton(_timeProvider);
            });
        }
    }
}
