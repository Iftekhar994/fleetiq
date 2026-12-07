using FleetIQ.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit.Sdk;

namespace FleetIQ.IntegrationTests.Persistence;

internal static class TestDatabase
{
    internal static ServiceCollection CreateServices()
    {
        var password = Environment.GetEnvironmentVariable("FLEETIQ_TEST_DB_PASSWORD");
        if (string.IsNullOrWhiteSpace(password))
            throw new XunitException("Set FLEETIQ_TEST_DB_PASSWORD privately before running integration tests.");

        var connection = new NpgsqlConnectionStringBuilder
        {
            Host = "localhost", Port = 5432, Database = "fleetiq_test", Username = "fleetiq_test_user",
            Password = password, Timeout = 5, CommandTimeout = 5, Pooling = false,
            IncludeErrorDetail = false, PersistSecurityInfo = false,
            Options = "-c search_path=public"
        };
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:FleetIQ"] = connection.ConnectionString }).Build());
        return services;
    }
}
