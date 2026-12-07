using FleetIQ.Infrastructure;
using FleetIQ.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit.Sdk;

namespace FleetIQ.IntegrationTests.Persistence;

public class PostgreSqlConnectionTests
{
    [Fact]
    public async Task RegisteredContext_ConnectsToTestDatabaseWithRestrictedLoginAndNoDevelopmentAccess()
    {
        // Arrange: discovery never reads credentials. Execution accepts only this process variable.
        var password = Environment.GetEnvironmentVariable("FLEETIQ_TEST_DB_PASSWORD");
        Assert.True(!string.IsNullOrWhiteSpace(password),
            "Set FLEETIQ_TEST_DB_PASSWORD privately in the test process environment before running integration tests.");

        // Do not let provider, connection, configuration or disposal exceptions disclose secrets.
        try
        {
            var connection = new NpgsqlConnectionStringBuilder
            {
                Host = "localhost",
                Port = 5432,
                Database = "fleetiq_test",
                Username = "fleetiq_test_user",
                Password = password,
                Timeout = 5,
                CommandTimeout = 5,
                Pooling = false,
                IncludeErrorDetail = false,
                PersistSecurityInfo = false
            };
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:FleetIQ"] = connection.ConnectionString
                })
                .Build();
            var services = new ServiceCollection();
            services.AddInfrastructure(configuration);
            await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true
            });
            await using var scope = provider.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<FleetIQDbContext>();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));

            // Act / Assert: opening is necessary to verify identity; identity is the first SQL query.
            await context.Database.OpenConnectionAsync(timeout.Token);
            await using (var identityCommand = context.Database.GetDbConnection().CreateCommand())
            {
                identityCommand.CommandText = "SELECT current_database(), session_user, current_user";
                identityCommand.CommandTimeout = 5;
                await using var reader = await identityCommand.ExecuteReaderAsync(timeout.Token);
                Assert.True(await reader.ReadAsync(timeout.Token), "The server did not return database identity.");
                Assert.True(reader.GetString(0) == "fleetiq_test",
                    "Database identity mismatch; no further SQL was executed.");
                Assert.True(reader.GetString(1) == "fleetiq_test_user" && reader.GetString(2) == "fleetiq_test_user",
                    "Login identity mismatch; no further SQL was executed.");
            }

            Assert.True(await context.Database.CanConnectAsync(timeout.Token),
                "EF Core could not confirm connectivity to the verified test database.");

            await using (var query = context.Database.GetDbConnection().CreateCommand())
            {
                query.CommandText = "SELECT 1";
                query.CommandTimeout = 5;
                Assert.True(await query.ExecuteScalarAsync(timeout.Token) is int value && value == 1,
                    "The read-only query did not return its expected result.");
            }

            await using (var privilegeQuery = context.Database.GetDbConnection().CreateCommand())
            {
                // PostgreSQL checks privilege metadata here; it never connects to fleetiq_dev.
                privilegeQuery.CommandText =
                    "SELECT has_database_privilege(current_user, 'fleetiq_dev', 'CONNECT')";
                privilegeQuery.CommandTimeout = 5;
                Assert.True(await privilegeQuery.ExecuteScalarAsync(timeout.Token) is false,
                    "The test login must not have CONNECT privilege on the development database.");
            }
        }
        catch (XunitException)
        {
            // All assertions above use fixed messages and never include connection values.
            throw;
        }
        catch (Exception)
        {
            // Intentionally omit the original exception and its inner exceptions.
            throw new XunitException(
                "PostgreSQL integration verification failed. Check the test service, restricted login, " +
                "private test password and timeouts locally. Underlying diagnostics are withheld to protect credentials.");
        }
    }
}
