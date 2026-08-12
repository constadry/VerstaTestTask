using DeliveryOrders.Web.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace DeliveryOrders.Tests.Unit;

public sealed class PersistenceConfigurationTests
{
    [Fact]
    public void AddDeliveryOrdersPersistence_WithUnsupportedProvider_FailsFastWithProviderName()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Persistence:Provider"] = "SqlServer"
            })
            .Build();

        var services = new ServiceCollection();
        var environment = new TestHostEnvironment("Testing");

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddDeliveryOrdersPersistence(configuration, environment));

        Assert.Contains("Unsupported persistence provider", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("SqlServer", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AddDeliveryOrdersPersistence_WithInMemoryOutsideTesting_IsRejected()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Persistence:Provider"] = "InMemory",
                ["Persistence:InMemoryDatabaseName"] = "DeliveryOrdersTests"
            })
            .Build();

        var services = new ServiceCollection();
        var environment = new TestHostEnvironment("Development");

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddDeliveryOrdersPersistence(configuration, environment));

        Assert.Contains("InMemory persistence is allowed only in Testing", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class TestHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;

        public string ApplicationName { get; set; } = "DeliveryOrders.Tests";

        public string ContentRootPath { get; set; } = Directory.GetCurrentDirectory();

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
