using System.Text;
using FleetIQ.Infrastructure;
using FleetIQ.Infrastructure.Identity;

namespace FleetIQ.Web.Provisioning;

public static class InitialManagerCommand
{
    public const string Switch = "--provision-initial-manager";
    public static bool IsRequested(string[] args) => args.Any(a => a.StartsWith(Switch, StringComparison.Ordinal));

    public static async Task<int> RunAsync(string[] args)
    {
        // Check before configuration is loaded, scopes are built, or any credential is requested.
        if (args.Length != 1 || args[0] != Switch || Console.IsInputRedirected ||
            Console.IsOutputRedirected || Console.IsErrorRedirected || !Environment.UserInteractive)
        {
            Console.Error.WriteLine("Provisioning requires an interactive terminal and only --provision-initial-manager. No credential arguments are accepted.");
            return 2;
        }
        try
        {
            // Consume our bare switch ourselves: ASP.NET configuration expects key/value switches.
            var builder = WebApplication.CreateBuilder(Array.Empty<string>());
            builder.Logging.ClearProviders();
            if (!builder.Environment.IsDevelopment())
            {
                Console.Error.WriteLine("This developer-operated command requires Development. Deployment provisioning is deferred to P08.");
                return 2;
            }
            builder.Services.AddInfrastructure(builder.Configuration);
            await using var app = builder.Build(); // Never Start/Run: no HTTP listener or endpoints.
            await using var scope = app.Services.CreateAsyncScope();
            var provisioning = scope.ServiceProvider.GetRequiredService<InitialManagerProvisioning>();
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(10));
            var ct = timeout.Token;
            if (!await provisioning.VerifyLocalDevelopmentTargetAsync(ct))
            {
                Console.Error.WriteLine("Refused: local development target or live database/login restriction checks failed.");
                return 3;
            }
            Console.WriteLine("Verified target: localhost:5432 / fleetiq_dev / fleetiq_dev_user (restricted login).");
            Console.Write("Type PROVISION fleetiq_dev to authorize first-account creation: ");
            if (Read(64, false) != "PROVISION fleetiq_dev") return 2;
            Console.Write("Full name: "); var name = Read(150, false).Trim();
            Console.Write("Email: "); var email = Read(256, false).Trim();
            Console.Write("Password (12+ characters, upper/lowercase, digit, symbol; 4 unique characters): ");
            var password = Read(1024, true);
            Console.Write("Confirm password: "); var confirmation = Read(1024, true);
            if (password != confirmation)
            {
                Console.Error.WriteLine("Password confirmation does not match. Nothing created.");
                return 4;
            }
            var result = await provisioning.ProvisionAsync(name, email, password, ct);
            Console.WriteLine(result.Status switch
            {
                ProvisioningStatus.Succeeded => $"Initial active Manager verified and committed. Account UUID: {result.UserId}",
                ProvisioningStatus.AccountsExist => "Refused: an account already exists. This command cannot recover or modify accounts.",
                ProvisioningStatus.UnexpectedRoles => "Refused: unexpected role configuration. No changes committed.",
                ProvisioningStatus.InvalidInput => "Invalid name, email or password input. No changes committed.",
                ProvisioningStatus.IdentityRejected => "Identity rejected account, password or role validation. No changes committed.",
                _ => "Provisioning failed. No success confirmed; review database state privately before retrying. Diagnostics withheld."
            });
            return result.Status == ProvisioningStatus.Succeeded ? 0 : result.Status == ProvisioningStatus.Failed ? 3 : 4;
        }
        catch (Exception)
        {
            Console.Error.WriteLine("Provisioning could not complete. Diagnostics withheld to protect credentials; verify configuration and database state privately.");
            return 3;
        }
    }

    private static string Read(int limit, bool masked)
    {
        var value = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) { Console.WriteLine(); return value.ToString(); }
            if (key.Key == ConsoleKey.Escape) throw new OperationCanceledException();
            if (key.Key == ConsoleKey.Backspace)
            {
                if (value.Length > 0) { value.Length--; Console.Write("\b \b"); }
            }
            else if (!char.IsControl(key.KeyChar))
            {
                if (value.Length >= limit) throw new InvalidOperationException();
                value.Append(key.KeyChar);
                Console.Write(masked ? '*' : key.KeyChar);
            }
        }
    }
}
