using FleetIQ.Infrastructure;
using FleetIQ.Infrastructure.Identity;
using FleetIQ.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FleetIQ.UnitTests.Infrastructure;

public class IdentityFoundationTests
{
    private static ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:FleetIQ"] = "Host=identity-test.invalid;Database=synthetic;Username=synthetic"
            }).Build());
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    [Fact]
    public void LoginServices_ResolveWithValidatedScopesAndSafeCookiePaths()
    {
        using var provider = CreateProvider();
        Assert.NotNull(provider.GetRequiredService<LoginTimingProtection>());
        using var scope = provider.CreateScope();
        Assert.IsType<AccountAuthentication>(scope.ServiceProvider.GetRequiredService<FleetIQ.Application.Identity.IAccountAuthentication>());
        var cookie = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(IdentityConstants.ApplicationScheme);
        Assert.Equal("/Account/Login", cookie.LoginPath.Value);
        Assert.Equal("/Account/AccessDenied", cookie.AccessDeniedPath.Value);
    }

    [Fact]
    public void IdentityModel_UsesUuidKeysAndPreservesSecurityRelationships()
    {
        using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var model = scope.ServiceProvider.GetRequiredService<FleetIQDbContext>().Model;
        foreach (var type in new[] { typeof(ApplicationUser), typeof(IdentityRole<Guid>) })
        {
            var entity = model.FindEntityType(type)!;
            var key = Assert.Single(entity.FindPrimaryKey()!.Properties);
            Assert.Equal(typeof(Guid), key.ClrType);
            Assert.Equal("uuid", key.GetColumnType());
            Assert.True(entity.FindProperty("ConcurrencyStamp")!.IsConcurrencyToken);
        }
        var links = model.FindEntityType(typeof(IdentityUserRole<Guid>))!;
        Assert.Equal(2, links.GetForeignKeys().Count());
        Assert.True(model.FindEntityType(typeof(ApplicationUser))!.GetIndexes()
            .Single(x => x.Properties.Single().Name == "NormalizedUserName").IsUnique);
        var user = new ApplicationUser { FullName = "Synthetic User" };
        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal(DateTimeKind.Utc, user.CreatedAt.Kind);
        Assert.False(user.IsActive);
        Assert.Null(user.DeactivatedAt);
    }

    [Fact]
    public void IdentityModel_RequiresApprovedFieldsAndUniqueNormalizedEmail()
    {
        using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var user = scope.ServiceProvider.GetRequiredService<FleetIQDbContext>().Model.FindEntityType(typeof(ApplicationUser))!;
        foreach (var (name, length) in new[] { ("FullName", 150), ("Email", 256), ("NormalizedEmail", 256) })
        {
            Assert.False(user.FindProperty(name)!.IsNullable);
            Assert.Equal(length, user.FindProperty(name)!.GetMaxLength());
        }
        Assert.True(user.GetIndexes().Single(x => x.Properties.Single().Name == "NormalizedEmail").IsUnique);
        Assert.Equal("timestamp with time zone", user.FindProperty("CreatedAt")!.GetColumnType());
        Assert.False(user.FindProperty("CreatedAt")!.IsNullable);
        Assert.Equal("timestamp with time zone", user.FindProperty("DeactivatedAt")!.GetColumnType());
        Assert.True(user.FindProperty("DeactivatedAt")!.IsNullable);
    }

    [Fact]
    public void IdentityServices_RegisterUsersRolesAndEfStores()
    {
        using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var services = scope.ServiceProvider;
        Assert.NotNull(services.GetRequiredService<UserManager<ApplicationUser>>());
        Assert.NotNull(services.GetRequiredService<RoleManager<IdentityRole<Guid>>>());
        Assert.NotNull(services.GetRequiredService<SignInManager<ApplicationUser>>());
        Assert.Contains("EntityFrameworkCore", services.GetRequiredService<IUserStore<ApplicationUser>>().GetType().Namespace!);
        Assert.Contains("EntityFrameworkCore", services.GetRequiredService<IRoleStore<IdentityRole<Guid>>>().GetType().Namespace!);
    }

    [Fact]
    public void IdentityOptions_RequireUniqueEmailAndConfiguredPasswordAndLockoutPolicies()
    {
        using var provider = CreateProvider();
        var options = provider.GetRequiredService<IOptions<IdentityOptions>>().Value;
        Assert.True(options.User.RequireUniqueEmail);
        Assert.False(options.SignIn.RequireConfirmedEmail);
        Assert.False(options.SignIn.RequireConfirmedAccount);
        Assert.Equal(12, options.Password.RequiredLength);
        Assert.Equal(4, options.Password.RequiredUniqueChars);
        Assert.True(options.Password.RequireDigit);
        Assert.True(options.Password.RequireUppercase);
        Assert.True(options.Password.RequireLowercase);
        Assert.True(options.Password.RequireNonAlphanumeric);
        Assert.True(options.Lockout.AllowedForNewUsers);
        Assert.Equal(5, options.Lockout.MaxFailedAccessAttempts);
        Assert.Equal(TimeSpan.FromMinutes(15), options.Lockout.DefaultLockoutTimeSpan);
    }

    [Fact]
    public void AuthenticationCookie_RequiresHttpsAndBoundedSessionWithStampValidation()
    {
        using var provider = CreateProvider();
        var options = provider.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(IdentityConstants.ApplicationScheme);
        Assert.Equal("__Host-FleetIQ.Auth", options.Cookie.Name);
        Assert.True(options.Cookie.HttpOnly);
        Assert.Equal(CookieSecurePolicy.Always, options.Cookie.SecurePolicy);
        Assert.Equal(SameSiteMode.Lax, options.Cookie.SameSite);
        Assert.Equal("/", options.Cookie.Path);
        Assert.Null(options.Cookie.Domain);
        Assert.Equal(TimeSpan.FromMinutes(30), options.ExpireTimeSpan);
        Assert.False(options.SlidingExpiration);
        Assert.NotNull(options.Events.OnValidatePrincipal);
        Assert.Equal(TimeSpan.FromMinutes(5), provider.GetRequiredService<IOptions<SecurityStampValidatorOptions>>().Value.ValidationInterval);
    }
}
