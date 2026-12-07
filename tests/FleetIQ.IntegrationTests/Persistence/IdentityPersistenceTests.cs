using System.Data.Common;
using FleetIQ.Infrastructure.Identity;
using FleetIQ.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit.Sdk;

namespace FleetIQ.IntegrationTests.Persistence;

public class IdentityPersistenceTests
{
    private const string Migration = "20261207005216_InitialIdentity";

    [Fact]
    public Task InitialMigration_IsRecordedAndAllSevenIdentityTablesExist() => RunAsync(async (db, ids, ct) =>
    {
        var names = new[] { "AspNetUsers", "AspNetRoles", "AspNetUserClaims", "AspNetRoleClaims",
            "AspNetUserLogins", "AspNetUserRoles", "AspNetUserTokens" };
        foreach (var name in names)
            Assert.True(await ScalarAsync(db, "SELECT to_regclass(@name) IS NOT NULL", ct,
                ("name", $"public.\"{name}\"")) is true, "An expected Identity table is missing.");
    });

    [Fact]
    public Task ValidUserAndRole_PersistWithUuidKeysUtcTimestampAndNullableDeactivation() => RunAsync(async (db, ids, ct) =>
    {
        var user = NewUser(ids);
        var role = NewRole(ids);
        db.Users.Add(user);
        db.Roles.Add(role);
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = role.Id });
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();
        var stored = await db.Users.SingleAsync(x => x.Id == user.Id, ct);
        Assert.True(stored.FullName == user.FullName && stored.Email == user.Email && stored.IsActive,
            "Synthetic user values did not round-trip.");
        Assert.True(stored.CreatedAt == user.CreatedAt && stored.CreatedAt.Kind == DateTimeKind.Utc,
            "UTC creation time did not round-trip.");
        Assert.Null(stored.DeactivatedAt);
        Assert.True(await db.UserRoles.AnyAsync(x => x.UserId == user.Id && x.RoleId == role.Id, ct),
            "User-to-role membership did not persist.");
        Assert.True(await ScalarAsync(db,
            "SELECT pg_typeof(u.\"Id\")::text = 'uuid' AND pg_typeof(r.\"Id\")::text = 'uuid' " +
            "FROM \"AspNetUsers\" u CROSS JOIN \"AspNetRoles\" r WHERE u.\"Id\"=@user AND r.\"Id\"=@role",
            ct, ("user", user.Id), ("role", role.Id)) is true, "User/role keys are not PostgreSQL UUIDs.");
        Assert.True(await ScalarAsync(db,
            "SELECT count(*)=2 FROM pg_constraint WHERE contype='p' " +
            "AND conrelid IN ('\"AspNetUsers\"'::regclass,'\"AspNetRoles\"'::regclass) " +
            "AND pg_get_constraintdef(oid)='PRIMARY KEY (\"Id\")'", ct) is true,
            "Expected user/role primary-key constraints are missing.");
    });

    [Fact]
    public Task DuplicateNormalizedEmail_IsRejectedByEmailIndex() => RunAsync(async (db, ids, ct) =>
    {
        var first = NewUser(ids);
        var second = NewUser(ids); // distinct UUID and username isolate the email constraint
        await InsertUserAsync(db, first, first.FullName, first.Email, first.NormalizedEmail, ct);
        await ExpectViolationAsync(db, () => InsertUserAsync(db, second, second.FullName, second.Email,
            first.NormalizedEmail, ct), "23505", "EmailIndex", null, ct);
    });

    [Theory]
    [InlineData("FullName")]
    [InlineData("Email")]
    [InlineData("NormalizedEmail")]
    public Task RequiredUserColumn_RejectsNull(string column) => RunAsync(async (db, ids, ct) =>
    {
        var user = NewUser(ids);
        await ExpectViolationAsync(db, () => InsertUserAsync(db, user,
            column == "FullName" ? null : user.FullName, column == "Email" ? null : user.Email,
            column == "NormalizedEmail" ? null : user.NormalizedEmail, ct), "23502", null, column, ct);
    });

    [Theory]
    [InlineData("FullName", 150)]
    [InlineData("Email", 256)]
    [InlineData("NormalizedEmail", 256)]
    public Task UserColumn_EnforcesMaximumLength(string column, int limit) => RunAsync(async (db, ids, ct) =>
    {
        var valid = NewUser(ids);
        var boundary = new string('x', limit);
        await InsertUserAsync(db, valid, column == "FullName" ? boundary : valid.FullName,
            column == "Email" ? boundary : valid.Email,
            column == "NormalizedEmail" ? boundary : valid.NormalizedEmail, ct);
        var invalid = NewUser(ids);
        var tooLong = new string('y', limit + 1);
        // PostgreSQL 22001 does not normally supply ColumnName/ConstraintName.
        await ExpectViolationAsync(db, () => InsertUserAsync(db, invalid,
            column == "FullName" ? tooLong : invalid.FullName, column == "Email" ? tooLong : invalid.Email,
            column == "NormalizedEmail" ? tooLong : invalid.NormalizedEmail, ct), "22001", null, null, ct);
    });

    [Theory]
    [InlineData(true, "FK_AspNetUserRoles_AspNetUsers_UserId")]
    [InlineData(false, "FK_AspNetUserRoles_AspNetRoles_RoleId")]
    public Task UserRole_RejectsMissingPrincipal(bool missingUser, string constraint) => RunAsync(async (db, ids, ct) =>
    {
        var user = NewUser(ids);
        var role = NewRole(ids);
        if (missingUser) db.Roles.Add(role); else db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        await ExpectViolationAsync(db, async () =>
        {
            await ScalarAsync(db, "INSERT INTO \"AspNetUserRoles\" (\"UserId\",\"RoleId\") VALUES (@user,@role)",
                ct, ("user", user.Id), ("role", role.Id));
        }, "23503", constraint, null, ct);
    });

    private sealed class RecordIds
    {
        internal List<Guid> Users { get; } = [];
        internal List<Guid> Roles { get; } = [];
    }

    private static ApplicationUser NewUser(RecordIds ids)
    {
        var id = Guid.NewGuid();
        ids.Users.Add(id);
        return new ApplicationUser
        {
            Id = id, FullName = "Synthetic Test User", Email = $"{id:N}@example.invalid",
            NormalizedEmail = $"{id:N}@EXAMPLE.INVALID", UserName = $"test-{id:N}",
            NormalizedUserName = $"TEST-{id:N}", IsActive = true,
            CreatedAt = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc)
        };
    }

    private static IdentityRole<Guid> NewRole(RecordIds ids)
    {
        var id = Guid.NewGuid();
        ids.Roles.Add(id);
        return new IdentityRole<Guid> { Id = id, Name = $"test-{id:N}", NormalizedName = $"TEST-{id:N}" };
    }

    private static async Task RunAsync(Func<FleetIQDbContext, RecordIds, CancellationToken, Task> test)
    {
        try
        {
            await using var provider = TestDatabase.CreateServices().BuildServiceProvider(
                new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<FleetIQDbContext>();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            var ct = timeout.Token;
            await db.Database.OpenConnectionAsync(ct);
            // First application SQL checks database AND both identities; no writes before all guards pass.
            Assert.True(await ScalarAsync(db, "SELECT current_database()='fleetiq_test' AND " +
                "session_user='fleetiq_test_user' AND current_user='fleetiq_test_user'", ct) is true,
                "Test database/login identity mismatch; no writes attempted.");
            Assert.True(await ScalarAsync(db, "SELECT NOT has_database_privilege(current_user,'fleetiq_dev','CONNECT')", ct)
                is true, "Development CONNECT privilege must be denied; no writes attempted.");
            Assert.True(await ScalarAsync(db, "SELECT to_regclass('public.\"__EFMigrationsHistory\"') IS NOT NULL", ct)
                is true, "InitialIdentity migration is missing; apply it privately before running these tests.");
            Assert.True(await ScalarAsync(db, "SELECT EXISTS (SELECT 1 FROM \"__EFMigrationsHistory\" " +
                "WHERE \"MigrationId\"=@migration AND \"ProductVersion\"='10.0.15')", ct, ("migration", Migration))
                is true, "Expected InitialIdentity migration history is missing.");
            var ids = new RecordIds();
            var transaction = await db.Database.BeginTransactionAsync(ct);
            try { await test(db, ids, ct); }
            finally
            {
                // Independent cleanup budget also runs after failed assertions or cancelled operations.
                using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                try { await transaction.RollbackAsync(cleanup.Token); }
                finally { await transaction.DisposeAsync(); }
                db.ChangeTracker.Clear();
                foreach (var id in ids.Users)
                    Assert.False(await db.Users.AsNoTracking().AnyAsync(x => x.Id == id, cleanup.Token),
                        "A synthetic user remained after rollback.");
                foreach (var id in ids.Roles)
                    Assert.False(await db.Roles.AsNoTracking().AnyAsync(x => x.Id == id, cleanup.Token),
                        "A synthetic role remained after rollback.");
                foreach (var id in ids.Users)
                    Assert.False(await db.UserRoles.AsNoTracking().AnyAsync(x => x.UserId == id, cleanup.Token),
                        "Synthetic membership remained after rollback.");
            }
        }
        catch (XunitException) { throw; }
        catch (Exception)
        {
            throw new XunitException("Identity PostgreSQL verification failed. Check the privately migrated test " +
                "database, restricted login and timeouts locally. Underlying diagnostics withheld to protect credentials.");
        }
    }

    private static async Task ExpectViolationAsync(FleetIQDbContext db, Func<Task> operation,
        string state, string? constraint, string? column, CancellationToken ct)
    {
        var transaction = db.Database.CurrentTransaction!;
        await transaction.CreateSavepointAsync("expected_violation", ct);
        PostgresException? error = null;
        try { await operation(); }
        catch (PostgresException exception) { error = exception; }
        finally { await transaction.RollbackToSavepointAsync("expected_violation", ct); }
        Assert.True(error is not null && error.SqlState == state &&
            (constraint is null || error.ConstraintName == constraint) && (column is null || error.ColumnName == column),
            "Expected PostgreSQL constraint/column violation was not observed.");
    }

    private static async Task InsertUserAsync(FleetIQDbContext db, ApplicationUser user,
        string? name, string? email, string? normalized, CancellationToken ct)
    {
        // Raw parameterized SQL intentionally bypasses model validation to test PostgreSQL constraints.
        await ScalarAsync(db, "INSERT INTO \"AspNetUsers\" (\"Id\",\"FullName\",\"Email\",\"NormalizedEmail\"," +
            "\"UserName\",\"NormalizedUserName\",\"IsActive\",\"CreatedAt\",\"EmailConfirmed\"," +
            "\"PhoneNumberConfirmed\",\"TwoFactorEnabled\",\"LockoutEnabled\",\"AccessFailedCount\") " +
            "VALUES (@id,@name,@email,@normalized,@username,@normalizedUser,true,@created,false,false,false,false,0)",
            ct, ("id", user.Id), ("name", name), ("email", email), ("normalized", normalized),
            ("username", user.UserName), ("normalizedUser", user.NormalizedUserName), ("created", user.CreatedAt));
    }

    private static async Task<object?> ScalarAsync(FleetIQDbContext db, string sql, CancellationToken ct,
        params (string Name, object? Value)[] values)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = 5;
        command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
        foreach (var (name, value) in values)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value ?? DBNull.Value;
            // Null text parameters still require a known PostgreSQL parameter type.
            if (value is null || value is string) parameter.DbType = System.Data.DbType.String;
            command.Parameters.Add(parameter);
        }
        return await command.ExecuteScalarAsync(ct);
    }
}
