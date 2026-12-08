using System.Collections.Concurrent;
using System.Data.Common;
using FleetIQ.Infrastructure.Identity;
using FleetIQ.Infrastructure.Persistence;
using FleetIQ.IntegrationTests.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit.Sdk;

namespace FleetIQ.IntegrationTests.Identity;

public class InitialManagerProvisioningTests
{
    private const string Password = "Synthetic!Manager92Test";
    private static string Email() => $"provision-{Guid.NewGuid():N}@example.invalid";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task Success_CreatesOrReusesRolesAndHashesActiveManagerPassword(bool reuse) => Run(async h =>
    {
        await using var scope = await h.Scope();
        var db = scope.ServiceProvider.GetRequiredService<FleetIQDbContext>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        if (!reuse)
            Assert.False(await db.Roles.AnyAsync(), "Role-creation scenario requires an initially empty role table; no existing roles are deleted.");
        else
            foreach (var name in new[] { "Manager", "Employee" })
                if (!await roles.RoleExistsAsync(name))
                    Assert.True((await roles.CreateAsync(new IdentityRole<Guid>(name) { Id = Guid.NewGuid() })).Succeeded);
        var prior = await db.Roles.AsNoTracking().ToDictionaryAsync(r => r.Id, r => r.ConcurrencyStamp);
        var email = Email();
        var result = await scope.ServiceProvider.GetRequiredService<InitialManagerProvisioning>()
            .ProvisionAsync("Synthetic Manager", email, Password);
        Assert.Equal(ProvisioningStatus.Succeeded, result.Status);
        var user = await db.Users.AsNoTracking().SingleAsync();
        Assert.True(user.Id != Guid.Empty && user.Id == result.UserId && user.IsActive && user.DeactivatedAt is null);
        Assert.Equal(DateTimeKind.Utc, user.CreatedAt.Kind);
        Assert.True(user.CreatedAt > DateTime.UtcNow.AddMinutes(-2));
        Assert.True(user.FullName == "Synthetic Manager" && user.Email == email);
        Assert.True(!string.IsNullOrWhiteSpace(user.PasswordHash) && user.PasswordHash != Password,
            "Identity must persist a hash, never the synthetic password.");
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<ApplicationUser>>();
        Assert.NotEqual(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, user.PasswordHash!, Password));
        Assert.Equal(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, user.PasswordHash!, "incorrect"));
        Assert.Equal(new[] { "Manager" }, await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().GetRolesAsync(user));
        Assert.Equal(new[] { "Employee", "Manager" }, await db.Roles.OrderBy(r => r.Name).Select(r => r.Name).ToArrayAsync());
        foreach (var pair in prior)
            Assert.Equal(pair.Value, (await db.Roles.AsNoTracking().SingleAsync(r => r.Id == pair.Key)).ConcurrencyStamp);

        var hash = user.PasswordHash;
        var stamp = user.SecurityStamp;
        Assert.Equal(ProvisioningStatus.AccountsExist, (await scope.ServiceProvider.GetRequiredService<InitialManagerProvisioning>()
            .ProvisionAsync("Another Synthetic Manager", Email(), Password)).Status);
        var unchanged = await db.Users.AsNoTracking().SingleAsync();
        Assert.True(unchanged.Id == user.Id && unchanged.PasswordHash == hash && unchanged.SecurityStamp == stamp);
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task AnyExistingAccount_RejectsWithoutChangingAccountOrRoles(bool active) => Run(async h =>
    {
        await using var scope = await h.Scope();
        var db = scope.ServiceProvider.GetRequiredService<FleetIQDbContext>();
        var user = new ApplicationUser { FullName = "Synthetic Existing", Email = Email(), UserName = Email(), IsActive = active };
        Assert.True((await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().CreateAsync(user, Password)).Succeeded);
        var priorRoles = await db.Roles.AsNoTracking().CountAsync();
        var before = await db.Users.AsNoTracking().SingleAsync();
        Assert.Equal(ProvisioningStatus.AccountsExist, (await scope.ServiceProvider.GetRequiredService<InitialManagerProvisioning>()
            .ProvisionAsync("Synthetic Manager", Email(), Password)).Status);
        var after = await db.Users.AsNoTracking().SingleAsync();
        Assert.True(before.Id == after.Id && before.IsActive == after.IsActive && before.PasswordHash == after.PasswordHash &&
            before.SecurityStamp == after.SecurityStamp && before.ConcurrencyStamp == after.ConcurrencyStamp && before.CreatedAt == after.CreatedAt);
        Assert.Equal(priorRoles, await db.Roles.CountAsync());
        Assert.False(await db.UserRoles.AnyAsync());
    });

    [Theory]
    [InlineData("short")]
    [InlineData("alllowercasepassword")]
    public Task InvalidPassword_RollsBackNewRolesAndAccount(string password) => Run(async h =>
    {
        await using var scope = await h.Scope();
        var db = scope.ServiceProvider.GetRequiredService<FleetIQDbContext>();
        var prior = await db.Roles.AsNoTracking().Select(r => r.Id).OrderBy(id => id).ToArrayAsync();
        Assert.Equal(ProvisioningStatus.IdentityRejected, (await scope.ServiceProvider.GetRequiredService<InitialManagerProvisioning>()
            .ProvisionAsync("Synthetic Manager", Email(), password)).Status);
        Assert.False(await db.Users.AnyAsync());
        Assert.False(await db.UserRoles.AnyAsync());
        Assert.Equal(prior, await db.Roles.AsNoTracking().Select(r => r.Id).OrderBy(id => id).ToArrayAsync());
    });

    [Fact]
    public Task MembershipWriteFailure_RollsBackUserAndNewRoles() => Run(async h =>
    {
        await using var scope = await h.Scope();
        var db = scope.ServiceProvider.GetRequiredService<FleetIQDbContext>();
        var prior = await db.Roles.AsNoTracking().Select(r => r.Id).OrderBy(id => id).ToArrayAsync();
        h.Records.FailMembership = true;
        Assert.Equal(ProvisioningStatus.Failed, (await scope.ServiceProvider.GetRequiredService<InitialManagerProvisioning>()
            .ProvisionAsync("Synthetic Manager", Email(), Password)).Status);
        Assert.True(h.Records.MembershipFailureObserved, "Failure must occur after account creation at membership persistence.");
        Assert.False(await db.Users.AnyAsync());
        Assert.False(await db.UserRoles.AnyAsync());
        Assert.Equal(prior, await db.Roles.AsNoTracking().Select(r => r.Id).OrderBy(id => id).ToArrayAsync());
    });

    [Fact]
    public Task UnexpectedRole_IsRejectedWithoutModification() => Run(async h =>
    {
        await using var scope = await h.Scope();
        var db = scope.ServiceProvider.GetRequiredService<FleetIQDbContext>();
        var role = new IdentityRole<Guid>("Synthetic-" + Guid.NewGuid().ToString("N")) { Id = Guid.NewGuid() };
        Assert.True((await scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>().CreateAsync(role)).Succeeded);
        Assert.Equal(ProvisioningStatus.UnexpectedRoles, (await scope.ServiceProvider.GetRequiredService<InitialManagerProvisioning>()
            .ProvisionAsync("Synthetic Manager", Email(), Password)).Status);
        Assert.False(await db.Users.AnyAsync());
        Assert.True(await db.Roles.AnyAsync(r => r.Id == role.Id && r.Name == role.Name));
    });

    [Fact]
    public Task ConcurrentInvocations_CommitExactlyOneInitialManager() => Run(async h =>
    {
        await using var first = await h.Scope();
        await using var second = await h.Scope();
        h.Gate.Enabled = true;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var results = await Task.WhenAll(
            first.ServiceProvider.GetRequiredService<InitialManagerProvisioning>().ProvisionAsync("Synthetic One", Email(), Password, timeout.Token),
            second.ServiceProvider.GetRequiredService<InitialManagerProvisioning>().ProvisionAsync("Synthetic Two", Email(), Password, timeout.Token));
        Assert.Single(results, r => r.Status == ProvisioningStatus.Succeeded);
        Assert.Single(results, r => r.Status == ProvisioningStatus.AccountsExist);
        await using var verify = await h.Scope();
        var db = verify.ServiceProvider.GetRequiredService<FleetIQDbContext>();
        var user = await db.Users.AsNoTracking().SingleAsync();
        Assert.True(user.IsActive);
        Assert.Equal(new[] { "Manager" }, await verify.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().GetRolesAsync(user));
        Assert.Equal(1, await db.UserRoles.CountAsync());
    });

    private static async Task Run(Func<Harness, Task> test)
    {
        Harness? harness = null;
        Exception? failure = null;
        try
        {
            harness = new Harness();
            await using (var initial = await harness.Scope())
            {
                var db = initial.ServiceProvider.GetRequiredService<FleetIQDbContext>();
                Assert.False(await db.Users.AnyAsync(), "Provisioning tests require an empty test user table. No accounts will be cleared.");
                Assert.False(await db.Roles.AnyAsync(r => r.Name != "Manager" && r.Name != "Employee"),
                    "Unexpected test roles exist. No existing roles will be cleared.");
                Assert.False(await db.RoleClaims.AnyAsync(), "Unexpected test role claims exist. No claims will be cleared.");
            }
            await test(harness);
        }
        catch (XunitException ex) { failure = ex; }
        catch (Exception) { failure = new XunitException("Provisioning PostgreSQL verification failed; underlying diagnostics withheld. Check isolated test state privately."); }
        finally
        {
            if (harness is not null)
            {
                try { await harness.Cleanup(); }
                catch (Exception)
                {
                    failure = new XunitException((failure?.Message ?? "") +
                        " Targeted fixture cleanup failed. Review synthetic UUIDs privately: " +
                        string.Join(',', harness.Records.Users.Keys.Concat(harness.Records.Roles.Keys)));
                }
                await harness.Provider.DisposeAsync();
            }
        }
        if (failure is not null) throw failure;
    }

    private sealed class Harness
    {
        internal readonly Records Records = new();
        internal readonly ConcurrentGate Gate = new();
        internal readonly ServiceProvider Provider;
        private readonly string connection;
        internal Harness()
        {
            connection = TestDatabase.CreateConnectionString();
            var services = TestDatabase.CreateServices(connection);
            services.AddDbContext<FleetIQDbContext>(o => o.UseNpgsql(connection).AddInterceptors(Records, Gate));
            Provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }

        internal async Task<AsyncServiceScope> Scope()
        {
            var scope = Provider.CreateAsyncScope();
            try
            {
                var db = scope.ServiceProvider.GetRequiredService<FleetIQDbContext>();
                var actual = new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString());
                Assert.True(actual.EquivalentTo(new NpgsqlConnectionStringBuilder(connection)) &&
                    actual.Host == "localhost" && actual.Port == 5432 && actual.Database == "fleetiq_test" &&
                    actual.Username == "fleetiq_test_user" && !actual.PersistSecurityInfo && !actual.IncludeErrorDetail &&
                    !actual.Pooling && actual.Options == "-c search_path=public",
                    "Unsafe provisioning test connection settings; no connection permitted.");
                await db.Database.OpenConnectionAsync();
                await using var command = db.Database.GetDbConnection().CreateCommand();
                command.CommandTimeout = 5;
                // Every independent scope (including cleanup) guards actual identity and development isolation first.
                command.CommandText = "SELECT current_database()='fleetiq_test' AND session_user='fleetiq_test_user' " +
                    "AND current_user='fleetiq_test_user' AND NOT has_database_privilege(current_user,'fleetiq_dev','CONNECT')";
                Assert.True(await command.ExecuteScalarAsync() is true, "Test identity/isolation guard failed; no writes permitted.");
                return scope;
            }
            catch { await scope.DisposeAsync(); throw; }
        }

        internal async Task Cleanup()
        {
            Records.FailMembership = false;
            Gate.Enabled = false;
            if (Records.Users.IsEmpty && Records.Roles.IsEmpty) return;
            // No account/role is selected by name for deletion. IDs are captured before each fixture save,
            // including failed/rolled-back saves and independently scoped concurrent attempts.
            await using var scope = await Scope();
            var db = scope.ServiceProvider.GetRequiredService<FleetIQDbContext>();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var ct = timeout.Token;
            var userIds = Records.Users.Keys.ToArray();
            var roleIds = Records.Roles.Keys.ToArray();
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.Users.Where(u => userIds.Contains(u.Id)).ExecuteDeleteAsync(ct);
            await db.Roles.Where(r => roleIds.Contains(r.Id)).ExecuteDeleteAsync(ct);
            await tx.CommitAsync(ct);
            Assert.False(await db.Users.AnyAsync(u => userIds.Contains(u.Id), ct));
            Assert.False(await db.Roles.AnyAsync(r => roleIds.Contains(r.Id), ct));
            Assert.False(await db.UserRoles.AnyAsync(r => userIds.Contains(r.UserId) || roleIds.Contains(r.RoleId), ct));
        }
    }

    private sealed class Records : SaveChangesInterceptor
    {
        internal readonly ConcurrentDictionary<Guid, byte> Users = new();
        internal readonly ConcurrentDictionary<Guid, byte> Roles = new();
        internal bool FailMembership;
        internal bool MembershipFailureObserved;
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            foreach (var entry in eventData.Context!.ChangeTracker.Entries().Where(e => e.State == EntityState.Added))
            {
                if (entry.Entity is ApplicationUser user) Users.TryAdd(user.Id, 0);
                if (entry.Entity is IdentityRole<Guid> role) Roles.TryAdd(role.Id, 0);
                if (FailMembership && entry.Entity is IdentityUserRole<Guid>)
                {
                    MembershipFailureObserved = true;
                    throw new InvalidOperationException("Synthetic membership persistence failure.");
                }
            }
            return ValueTask.FromResult(result);
        }
    }

    private sealed class ConcurrentGate : DbCommandInterceptor
    {
        internal bool Enabled;
        private int arrivals;
        private readonly TaskCompletionSource ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Enabled && command.CommandText.Contains("pg_advisory_xact_lock", StringComparison.Ordinal))
            {
                if (Interlocked.Increment(ref arrivals) == 2) ready.TrySetResult();
                await ready.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
            }
            return result;
        }
    }
}
