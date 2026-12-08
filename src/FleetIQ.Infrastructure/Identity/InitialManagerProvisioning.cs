using System.ComponentModel.DataAnnotations;
using System.Data;
using FleetIQ.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FleetIQ.Infrastructure.Identity;

public enum ProvisioningStatus { Succeeded, InvalidInput, AccountsExist, UnexpectedRoles, IdentityRejected, Failed }

public sealed record ProvisioningResult(ProvisioningStatus Status, Guid? UserId = null);

// Deliberately has no HTTP/Application entry point. Only the explicit Web terminal command invokes it.
public sealed class InitialManagerProvisioning(
    FleetIQDbContext db, UserManager<ApplicationUser> users, RoleManager<IdentityRole<Guid>> roles)
{
    public async Task<bool> VerifyLocalDevelopmentTargetAsync(CancellationToken ct)
    {
        var target = new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString());
        if (target.Host != "localhost" || target.Port != 5432 || target.Database != "fleetiq_dev" ||
            target.Username != "fleetiq_dev_user" || target.Multiplexing) return false;

        await db.Database.OpenConnectionAsync(ct);
        // First SQL is read-only. Keep this scoped connection open through confirmation and provisioning.
        await using var check = db.Database.GetDbConnection().CreateCommand();
        check.CommandTimeout = 5;
        check.CommandText = "SELECT current_database()='fleetiq_dev' AND session_user='fleetiq_dev_user' " +
            "AND current_user='fleetiq_dev_user' AND NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole " +
            "AND NOT rolreplication AND NOT rolbypassrls " +
            "AND NOT pg_has_role(current_user, (SELECT datdba FROM pg_database WHERE datname=current_database()), 'MEMBER') " +
            "AND NOT has_database_privilege(current_user,'fleetiq_test','CONNECT') " +
            "FROM pg_roles WHERE rolname=current_user";
        return await check.ExecuteScalarAsync(ct) is true;
    }

    public static bool IsValidInput(string name, string email, string password) =>
        !string.IsNullOrWhiteSpace(name) && name == name.Trim() && name.Length <= 150 &&
        !name.Any(char.IsControl) && !string.IsNullOrWhiteSpace(email) && email == email.Trim() &&
        email.Length <= 256 && !email.Any(char.IsControl) && new EmailAddressAttribute().IsValid(email) &&
        password.Length is > 0 and <= 1024 && !password.Any(char.IsControl);

    public async Task<ProvisioningResult> ProvisionAsync(string name, string email, string password,
        CancellationToken ct = default)
    {
        if (!IsValidInput(name, email, password)) return new(ProvisioningStatus.InvalidInput);

        // READ COMMITTED takes a fresh snapshot after the competing initializer releases its lock.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var committed = false;
        try
        {
            // Stable FleetIQ-specific key; transaction disposal releases it even after process/connection loss.
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(714209824041::bigint)", ct);
            // Also exclude non-cooperating user/role writers for the initialization decision and commit.
            await db.Database.ExecuteSqlRawAsync(
                "LOCK TABLE \"AspNetUsers\", \"AspNetRoles\", \"AspNetRoleClaims\" IN SHARE ROW EXCLUSIVE MODE", ct);
            if (await db.Users.AnyAsync(ct)) return new(ProvisioningStatus.AccountsExist);

            string[] approved = ["Manager", "Employee"];
            var existing = await db.Roles.AsNoTracking().ToListAsync(ct);
            if (existing.Any(r => r.Id == Guid.Empty || !approved.Contains(r.Name, StringComparer.Ordinal) ||
                    r.NormalizedName != roles.NormalizeKey(r.Name)) ||
                existing.GroupBy(r => r.Name).Any(g => g.Count() != 1) || await db.RoleClaims.AnyAsync(ct))
                return new(ProvisioningStatus.UnexpectedRoles);

            foreach (var role in approved)
                if (!existing.Any(r => r.Name == role) &&
                    !(await roles.CreateAsync(new IdentityRole<Guid>(role) { Id = Guid.NewGuid() })).Succeeded)
                    return new(ProvisioningStatus.IdentityRejected);

            var user = new ApplicationUser
            {
                FullName = name, Email = email, UserName = email,
                IsActive = true, CreatedAt = DateTime.UtcNow
            };
            if (!(await users.CreateAsync(user, password)).Succeeded ||
                !(await users.AddToRoleAsync(user, "Manager")).Succeeded)
                return new(ProvisioningStatus.IdentityRejected);

            var stored = await db.Users.AsNoTracking().SingleAsync(ct);
            var memberships = await users.GetRolesAsync(user);
            if (stored.Id != user.Id || stored.Id == Guid.Empty || !stored.IsActive ||
                stored.DeactivatedAt is not null || stored.CreatedAt.Kind != DateTimeKind.Utc ||
                stored.FullName != name || stored.Email != email || string.IsNullOrEmpty(stored.PasswordHash) ||
                !await users.CheckPasswordAsync(user, password) ||
                memberships.Count != 1 || memberships[0] != "Manager")
                return new(ProvisioningStatus.Failed);

            await transaction.CommitAsync(ct);
            committed = true;
            return new(ProvisioningStatus.Succeeded, user.Id);
        }
        catch (Exception)
        {
            // Never forward Identity descriptions, provider diagnostics, input values or connection strings.
            return new(ProvisioningStatus.Failed);
        }
        finally
        {
            try
            {
                if (!committed)
                {
                    using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                    await transaction.RollbackAsync(cleanup.Token);
                }
            }
            finally { db.ChangeTracker.Clear(); }
        }
    }
}
