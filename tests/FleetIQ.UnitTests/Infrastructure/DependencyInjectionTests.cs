using System.Data;
using FleetIQ.Infrastructure;
using FleetIQ.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FleetIQ.UnitTests.Infrastructure;

public class DependencyInjectionTests
{
    // Synthetic endpoint only; these tests never open a connection.
    private const string SyntheticConnection =
        "Host=unit-test.invalid;Database=synthetic;Username=synthetic;Timeout=1;Command Timeout=1";

    [Fact]
    public void AddInfrastructure_WhenConnectionKeyIsMissing_RejectsConfigurationWithoutLeakingValues()
    {
        // Arrange: an unrelated synthetic secret must not appear in the error.
        var configuration = CreateConfiguration(new Dictionary<string, string?>
        {
            ["Unrelated:Secret"] = "synthetic-marker-never-a-real-secret"
        });
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddInfrastructure(configuration));

        // Assert: the complete diagnostic is fixed and contains only the required key.
        Assert.Equal(
            "Required configuration 'ConnectionStrings:FleetIQ' is missing or empty.",
            exception.Message);
        Assert.Null(exception.InnerException);
        Assert.DoesNotContain("synthetic-marker", exception.ToString());
        Assert.DoesNotContain(services, service => service.ServiceType == typeof(FleetIQDbContext));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void AddInfrastructure_WhenConnectionValueIsBlank_RejectsConfigurationWithSanitizedError(
        string? connectionString)
    {
        // Arrange
        var configuration = CreateConfiguration(new Dictionary<string, string?>
        {
            ["ConnectionStrings:FleetIQ"] = connectionString
        });
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddInfrastructure(configuration));

        // Assert
        Assert.Equal(
            "Required configuration 'ConnectionStrings:FleetIQ' is missing or empty.",
            exception.Message);
        Assert.Null(exception.InnerException);
        Assert.DoesNotContain(services, service => service.ServiceType == typeof(FleetIQDbContext));
    }

    [Fact]
    public void AddInfrastructure_WithSyntheticConfiguration_RegistersNpgsqlWithoutOpeningConnection()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        var configuration = CreateConfiguration(new Dictionary<string, string?>
        {
            ["ConnectionStrings:FleetIQ"] = SyntheticConnection
        });

        // Act
        var result = services.AddInfrastructure(configuration);
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<FleetIQDbContext>();

        // Assert
        Assert.Same(services, result);
        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", context.Database.ProviderName);
        Assert.Equal(SyntheticConnection, context.Database.GetConnectionString());
        Assert.Equal(ConnectionState.Closed, context.Database.GetDbConnection().State);
    }

    [Fact]
    public void AddInfrastructure_ContextIsSharedWithinScopeAndDifferentAcrossScopes()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(CreateConfiguration(new Dictionary<string, string?>
        {
            ["ConnectionStrings:FleetIQ"] = SyntheticConnection
        }));
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });
        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();

        // Act
        var first = firstScope.ServiceProvider.GetRequiredService<FleetIQDbContext>();
        var sameScope = firstScope.ServiceProvider.GetRequiredService<FleetIQDbContext>();
        var otherScope = secondScope.ServiceProvider.GetRequiredService<FleetIQDbContext>();

        // Assert
        var registration = Assert.Single(services, service => service.ServiceType == typeof(FleetIQDbContext));
        Assert.Equal(ServiceLifetime.Scoped, registration.Lifetime);
        Assert.Same(first, sameScope);
        Assert.NotSame(first, otherScope);
        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<FleetIQDbContext>());
    }

    private static IConfigurationRoot CreateConfiguration(Dictionary<string, string?> values)
        => new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
