using Microsoft.AspNetCore.Builder;
using System.Net;
using System.Data.Common;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Text.RegularExpressions;
using FleetIQ.Infrastructure.Identity;
using FleetIQ.Infrastructure.Persistence;
using FleetIQ.IntegrationTests.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Xunit.Sdk;

namespace FleetIQ.IntegrationTests.Identity;

public sealed class LoginHttpTests
{
    private const string Password = "Synthetic!Login92Test";
    private const string Failure = "Unable to sign in. Check your credentials and try again.";

    [Theory]
    [InlineData(false, "https://untrusted.invalid", "")]
    [InlineData(false, "//untrusted.invalid", "")]
    [InlineData(false, "/Home/Privacy?source=login&mode=local", "/Home/Privacy?source=login&mode=local")]
    [InlineData(true, "https://untrusted.invalid", "")]
    [InlineData(true, "//untrusted.invalid", "")]
    [InlineData(true, "/Home/Privacy?source=login&mode=local", "/Home/Privacy?source=login&mode=local")]
    public async Task ReturnUrls_AreSanitizedOnGetAndInvalidPostWithoutDatabase(bool post, string returnUrl, string expected)
    {
        using var factory = new TestHost("Host=http-test.invalid;Database=synthetic;Username=synthetic");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        var html = await client.GetStringAsync("/Account/Login?returnUrl=" + Uri.EscapeDataString(returnUrl));
        if (post)
        {
            using var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string,string>
            {
                ["Email"] = "invalid-email", ["Password"] = "DoNotRedisplay!92",
                ["ReturnUrl"] = returnUrl, ["__RequestVerificationToken"] = Token(html)
            }));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            html = await response.Content.ReadAsStringAsync();
            Assert.Contains("not a valid e-mail address", html);
            Assert.Contains("invalid-email", html);
            Assert.DoesNotContain("DoNotRedisplay!92", html);
        }
        var hidden = Regex.Match(html, "<input[^>]*name=\"ReturnUrl\"[^>]*>").Value;
        Assert.False(string.IsNullOrEmpty(hidden), "ReturnUrl hidden input must exist.");
        var rendered = WebUtility.HtmlDecode(Regex.Match(hidden, "value=\"([^\"]*)\"").Groups[1].Value);
        Assert.Equal(expected, rendered);
        if (expected.Length == 0) Assert.DoesNotContain(returnUrl, html);
        Assert.True(factory.Connections.Attempts == 0, "ReturnUrl regression must not open a database connection.");
    }

    [Fact]
    public async Task PublicSecuritySurface_UsesAntiforgeryValidationAndRateLimitingWithoutDatabase()
    {
        using var factory = new TestHost("Host=http-test.invalid;Database=synthetic;Username=synthetic");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FleetIQDbContext>();
            var configured = new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString());
            Assert.True(configured.Host == "http-test.invalid" && configured.Database == "synthetic"
                && configured.Username == "synthetic", "Credential-free HTTP configuration must be synthetic.");
        }
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/Account/Logout")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/Account/AccessDenied")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync("/Account/Logout", new FormUrlEncodedContent([]))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/Account/Login", new FormUrlEncodedContent([]))).StatusCode);
        var blockedConnections = factory.Connections;
        var limited = false;
        for (var i = 0; i < 30; i++)
        {
            var html = await client.GetStringAsync("/Account/Login");
            using var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string,string>
            { ["Email"] = "invalid-email", ["Password"] = "", ["__RequestVerificationToken"] = Token(html) }));
            if (response.StatusCode == HttpStatusCode.TooManyRequests) { limited = true; break; }
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("The Password field is required.", await response.Content.ReadAsStringAsync());
        }
        Assert.True(limited, "Login submission limit was not enforced.");
        Assert.True(blockedConnections.Attempts == 0, "Credential-free HTTP test attempted a database connection.");
    }

    [Fact]
    public async Task LoginLogout_EnforcesSecurityOverHttp()
    {
        // This fixture must commit across HTTP scopes. Every write follows identity/isolation guards.
        var connection = TestDatabase.CreateConnectionString();
        await using var services = TestDatabase.CreateServices(connection).BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FleetIQDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var id = Guid.NewGuid();
        Exception? failure = null;
        var fixtureAttempted = false;
        try
        {
            await Guard(db, connection);
            using var factory = new TestHost(connection, databaseScenario: true);
            // Inspect and connect the actual host context independently, before fixtures or HTTP credentials.
            await using (var hostScope = factory.Services.CreateAsyncScope())
                await Guard(hostScope.ServiceProvider.GetRequiredService<FleetIQDbContext>(), connection);
            var user = new ApplicationUser
            {
                Id = id, FullName = "Synthetic HTTP test", UserName = "http-" + id.ToString("N"),
                Email = id.ToString("N") + "@example.invalid", IsActive = true
            };
            fixtureAttempted = true;
            Assert.True((await users.CreateAsync(user, Password)).Succeeded, "Synthetic fixture creation failed.");
            using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
            { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = true });

            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/Account/Logout")).StatusCode);
            Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync("/Account/Logout", new FormUrlEncodedContent([]))).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/Account/Login", new FormUrlEncodedContent([]))).StatusCode);

            async Task<HttpResponseMessage> Login(string email, string password, string target = "/")
            {
                var html = await client.GetStringAsync("/Account/Login");
                var token = Token(html);
                return await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string,string>
                { ["Email"] = email, ["Password"] = password, ["ReturnUrl"] = target, ["__RequestVerificationToken"] = token }));
            }
            async Task Reject(string email, string password)
            {
                using var response = await Login(email, password);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                var body = await response.Content.ReadAsStringAsync();
                Assert.Contains(Failure, body);
                Assert.DoesNotContain(password, body);
                Assert.False(response.Headers.TryGetValues("Set-Cookie", out var cookies) && cookies.Any(c => c.StartsWith("__Host-FleetIQ.Auth=")));
            }
            // GET never reflects an unsafe redirect; the password input has no value attribute.
            var loginPage = await client.GetStringAsync("/Account/Login?returnUrl=https://untrusted.invalid");
            Assert.DoesNotContain("https://untrusted.invalid", loginPage);
            await Reject("unknown-" + id + "@example.invalid", Password);
            user.IsActive = false;
            Assert.True((await users.UpdateAsync(user)).Succeeded);
            await Reject(user.Email, Password);
            user.IsActive = true;
            Assert.True((await users.UpdateAsync(user)).Succeeded);
            for (var i = 0; i < 5; i++) await Reject(user.Email, "Incorrect!Password92");
            await db.Entry(user).ReloadAsync();
            Assert.True(await users.IsLockedOutAsync(user));
            Assert.InRange((user.LockoutEnd!.Value - DateTimeOffset.UtcNow).TotalMinutes, 14, 15.1);
            await Reject(user.Email, Password);
            // Advance the stored deadline rather than waiting fifteen minutes.
            Assert.True((await users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(-1))).Succeeded);
            using var success = await Login(user.Email.ToUpperInvariant(), Password, "https://untrusted.invalid/");
            Assert.Equal(HttpStatusCode.Redirect, success.StatusCode);
            Assert.Equal("/", success.Headers.Location?.OriginalString);
            var cookie = success.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("__Host-FleetIQ.Auth="));
            var attributes = cookie.Split(';').Skip(1).Select(a => a.Trim()).ToArray();
            Assert.True(attributes.Any(a => a.Equals("secure", StringComparison.OrdinalIgnoreCase)), "Authentication cookie must be Secure.");
            Assert.True(attributes.Any(a => a.Equals("httponly", StringComparison.OrdinalIgnoreCase)), "Authentication cookie must be HttpOnly.");
            Assert.True(attributes.Any(a => a.Equals("samesite=lax", StringComparison.OrdinalIgnoreCase)), "Authentication cookie must use SameSite Lax.");
            Assert.False(attributes.Any(a => a.StartsWith("expires=", StringComparison.OrdinalIgnoreCase)), "Authentication cookie must be nonpersistent.");
            Assert.False(attributes.Any(a => a.StartsWith("domain=", StringComparison.OrdinalIgnoreCase)), "Host cookie must not set Domain.");
            Assert.Contains("Sign Out", await client.GetStringAsync("/"));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/Account/Logout", new FormUrlEncodedContent([]))).StatusCode);
            var home = await client.GetStringAsync("/");
            using var logout = await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string,string>
            { ["__RequestVerificationToken"] = Token(home), ["returnUrl"] = "//untrusted.invalid" }));
            Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
            Assert.Equal("/", logout.Headers.Location?.OriginalString);
            Assert.Contains("Sign In", await client.GetStringAsync("/"));
            Assert.DoesNotContain("Sign Out", await client.GetStringAsync("/"));

            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/Account/AccessDenied")).StatusCode);
        }
        catch (XunitException ex) { failure = ex; }
        catch { failure = new XunitException("HTTP Identity verification failed; database diagnostics suppressed."); }
        finally
        {
            if (fixtureAttempted)
            {
                try
                {
                    await using var cleanupScope = services.CreateAsyncScope();
                    var cleanup = cleanupScope.ServiceProvider.GetRequiredService<FleetIQDbContext>();
                    await Guard(cleanup, connection);
                    await cleanup.Users.Where(u => u.Id == id).ExecuteDeleteAsync();
                    Assert.False(await cleanup.Users.AnyAsync(u => u.Id == id), "Synthetic HTTP fixture cleanup failed.");
                }
                catch
                {
                    // Retain the original safe assertion and explicitly flag cleanup without inner exceptions.
                    var original = failure?.Message;
                    failure = new XunitException((original is null ? "" : original + "\n") +
                        "Synthetic HTTP fixture cleanup failed; review test-only UUID " + id + " privately.");
                }
            }
        }
        if (failure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private static string Token(string html) => WebUtility.HtmlDecode(Regex.Match(html,
        "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);

    private static async Task Guard(FleetIQDbContext db, string expected)
    {
        // Compare before opening; use a boolean assertion so configuration is never printed.
        var actual = new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString());
        var target = new NpgsqlConnectionStringBuilder(expected);
        Assert.True(actual.EquivalentTo(target), "HTTP test database configuration differs from the fixed test target.");
        Assert.True(actual.Host == "localhost" && actual.Port == 5432 && actual.Database == "fleetiq_test"
            && actual.Username == "fleetiq_test_user" && !actual.PersistSecurityInfo && !actual.IncludeErrorDetail
            && !actual.Pooling && actual.Options == "-c search_path=public",
            "Unsafe HTTP test database target or connection settings.");
        await db.Database.OpenConnectionAsync();
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandTimeout = 5;
        command.CommandText = "SELECT current_database()='fleetiq_test' AND session_user='fleetiq_test_user' AND current_user='fleetiq_test_user' AND NOT has_database_privilege(current_user,'fleetiq_dev','CONNECT')";
        Assert.True((bool)(await command.ExecuteScalarAsync())!, "Test identity/isolation guard failed.");
    }

    private sealed class TestHost(string connection, bool databaseScenario = false) : WebApplicationFactory<Program>
    {
        internal RejectConnections Connections { get; } = new();
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:FleetIQ", connection);
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.Sources.Clear();
                configuration.AddInMemoryCollection(new Dictionary<string,string?>
                { ["ConnectionStrings:FleetIQ"] = connection });
            });
            builder.ConfigureTestServices(services =>
            {
                services.AddDbContext<FleetIQDbContext>(options =>
                {
                    options.UseNpgsql(connection);
                    if (!databaseScenario) options.AddInterceptors(Connections);
                });
                if (databaseScenario)
                {
                    // Only this authentication scenario bypasses limiting; the dedicated HTTP scenario tests real policy.
                    services.RemoveAll<IConfigureOptions<RateLimiterOptions>>();
                    services.AddRateLimiter(options => options.AddPolicy("login", _ =>
                        RateLimitPartition.GetNoLimiter("authentication-scenario")));
                }
            });
            builder.ConfigureLogging(logging => logging.ClearProviders());
        }
    }
    private sealed class RejectConnections : DbConnectionInterceptor
    {
        internal int Attempts { get; private set; }
        public override InterceptionResult ConnectionOpening(DbConnection connection, ConnectionEventData eventData, InterceptionResult result)
        { Attempts++; throw new XunitException("Database connections are forbidden in the credential-free HTTP test."); }
        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(DbConnection connection, ConnectionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
        { Attempts++; throw new XunitException("Database connections are forbidden in the credential-free HTTP test."); }
    }
}