using DeliveryOrders.Web.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;

namespace DeliveryOrders.Tests.Unit;

public sealed class SeedConfigurationTests
{
    [Fact]
    public void DemoOrderSeeder_UsesTypedSeedOptionsInsteadOfRawConfiguration()
    {
        var method = typeof(DemoOrderSeeder).GetMethod(nameof(DemoOrderSeeder.SeedAsync));

        Assert.NotNull(method);
        Assert.DoesNotContain(method.GetParameters(), parameter => parameter.ParameterType == typeof(IConfiguration));
        Assert.Contains(method.GetParameters(), parameter => parameter.ParameterType.Name == "SeedOptions");
    }
}
