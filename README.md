# FleetIQ

Intelligent Fleet & Transport Management System — V1. A commercial-minded, single-organization application for approximately 5–30 vehicles. The practicum release and production acceptance are distinct.

## Status

P00 and P01 are complete at their respective verification levels. P02.01 is verified and developer-approved. P02.02 remains in progress: dependencies and persistence registration are implemented; the developer confirmed database isolation, private development configuration and all six startup/browser regression checks. Task 4 adds database-free unit tests and a read-only PostgreSQL integration test. Actual EF Core connectivity and final subphase approval remain pending developer integration verification. No FleetIQ business features or database schema are implemented. See [progress](docs/PROGRESS.md) for actual verification results.

## Stack and layout

C#, .NET 10 LTS, ASP.NET Core MVC, PostgreSQL, EF Core, Identity, Razor, Bootstrap, Chart.js and xUnit. One modular monolith; one deployable Web application.

- `FleetIQ.sln` — traditional Visual Studio solution format
- `src/FleetIQ.Domain`, `src/FleetIQ.Application`, `src/FleetIQ.Infrastructure`, `src/FleetIQ.Web`
- `tests/FleetIQ.UnitTests`, `tests/FleetIQ.IntegrationTests`
- `docs/` — engineering documentation and retained baselines.

## Development setup

Workspace: `D:\Development\FleetIQ`. Install .NET SDK 10.0.404; VS Code with C# and C# Dev Kit is the agreed editor setup. `global.json` selects stable SDK 10.0.404 with `latestFeature` roll-forward (a later stable .NET 10 feature band may be selected if installed); prerelease selection is disabled. Both 10.0.404 and 11.0.100 were found installed; repository commands select 10.0.404. The .NET 11 installation is preserved.

PostgreSQL 18.7 / pgAdmin 4 and Git 2.56.1.windows.1 were previously developer-reported. The Task 2 database setup is described below; EF Core connectivity remains pending. Do not reuse the practice repository. Run each command separately in PowerShell from the repository root:

```powershell
Set-Location D:\Development\FleetIQ
```

```powershell
dotnet --version
```

```powershell
dotnet sln FleetIQ.sln list
```

```powershell
dotnet restore FleetIQ.sln
```

```powershell
dotnet build FleetIQ.sln --no-restore
```

```powershell
dotnet test tests/FleetIQ.UnitTests/FleetIQ.UnitTests.csproj --no-build
```

Restore needs access to NuGet for the Infrastructure provider and xUnit packages. Infrastructure references `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.4 and, since Task 3 directly uses its APIs, `Microsoft.EntityFrameworkCore` 10.0.15. Relational, Abstractions and Analyzers resolve at 10.0.15; the Npgsql driver resolves at 10.0.4. See [dependency selection](docs/DECISIONS.md#p0202--task-1-dependency-configuration--7-december-2026). Both test projects add only `Microsoft.Extensions.Configuration` 10.0.15 for isolated in-memory configuration; xUnit tooling is unchanged. The empty template tests have been replaced. Unit tests exercise configuration and dependency injection; the integration test verifies real connectivity and login isolation when run privately. Business-rule, schema, transaction and concurrency tests remain for their approved features.

## Database setup and secure configuration

Task 2 was completed and verified by the developer on PostgreSQL 18.7 at `localhost:5432`:

| Environment | Database | Restricted login |
| --- | --- | --- |
| Development | `fleetiq_dev` | `fleetiq_dev_user` |
| Test | `fleetiq_test` | `fleetiq_test_user` |

The databases are administrator-owned; the two restricted logins use separate passwords and can create schema objects only within their respective databases. The developer verified both logins and denied cross-database CONNECT privileges. This records existing setup, not EF Core connectivity evidence. Do not use an administrator account to run the application or tests. Integration test configuration is fixed to the test database and login, independently of Web configuration.

Web has a `UserSecretsId` in its project file. For local development, the developer must privately supply **`ConnectionStrings:FleetIQ`** through ASP.NET Core User Secrets for `src/FleetIQ.Web/FleetIQ.Web.csproj`, using the development database and restricted development login above. Use Secret Manager's `set` operation with that project; it accepts JSON through standard input, avoiding a literal credential value in terminal history or command arguments. Supply the real value only on the developer's machine, outside Codex/chat and repository files. No credential-bearing example or fallback is provided here. Do not list or print stored secrets for verification.

`WebApplication.CreateBuilder` loads User Secrets automatically in Development. User Secrets keeps values outside the repository but does not encrypt them; protect the local user account and use it only for development. Deployment must supply the same configuration key through the hosting platform's protected secret configuration, for example an injected environment variable named **`ConnectionStrings__FleetIQ`**. Use deployment-specific restricted credentials; never deploy local User Secrets or commit credentials to appsettings, launch profiles, scripts or documentation. See [Microsoft's secret configuration guidance](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets?view=aspnetcore-10.0).

`AddInfrastructure` rejects a missing, empty or whitespace-only value before Web builds, with an exception naming only `ConnectionStrings:FleetIQ`. `AddDbContext` registers a scoped context and `UseNpgsql` selects the PostgreSQL provider; sensitive-data logging is not enabled. Registration does not open a database connection or create schema objects. No schema creation or migration runs during startup.

The developer privately configured the key and confirmed all six application startup/browser regression checks after Task 3. Missing/blank-configuration behavior is now verified by unit tests. Actual EF Core database connectivity remains pending the private integration run; passing a build or loading Home does not prove database connectivity.

## Unit and integration tests

`FleetIQ.UnitTests` directly references Domain, Application and Infrastructure; `FleetIQ.IntegrationTests` directly references only Infrastructure. Production references are unchanged. `DependencyInjectionTests` has seven cases: missing configuration, four null/empty/whitespace inputs, Npgsql registration with a closed connection, and context identity within/across scopes. They use an in-memory synthetic configuration with a reserved `.invalid` endpoint, never Web configuration or a database. The scoped service is shared within one scope and differs between scopes; resolving it from the root is rejected with scope validation enabled.

Run the unit command above after restoring and building. Discover integration tests without executing test bodies or reading credentials:

```powershell
dotnet test tests/FleetIQ.IntegrationTests/FleetIQ.IntegrationTests.csproj --no-build --list-tests
```

To execute the integration test, the developer must privately supply only the test login's password in the **process environment variable `FLEETIQ_TEST_DB_PASSWORD`**, in the same terminal that launches `dotnet test`. Use a trusted local secret-input mechanism; do not put a literal password in shell history, source files, arguments or chat. Do not use development or administrator credentials. The test reads this variable only inside its test method; missing/blank input fails explicitly with a sanitized message and never silently skips. No appsettings, User Secrets, development connection string or alternate database/login is consulted.

Once the private process variable is configured, run:

```powershell
dotnet test tests/FleetIQ.IntegrationTests/FleetIQ.IntegrationTests.csproj --no-build
```

Clear the process variable after the private run (this does not modify machine/user environment settings):

```powershell
Remove-Item Env:FLEETIQ_TEST_DB_PASSWORD -ErrorAction SilentlyContinue
```

The one integration test resolves the actual registered `FleetIQDbContext`. `NpgsqlConnectionStringBuilder` fixes localhost:5432, `fleetiq_test` and `fleetiq_test_user`, with 5-second connection/command timeouts, a 30-second cancellation limit and pooling disabled. After opening, its first application SQL verifies database, session login and current login. Only after those checks does it confirm `CanConnectAsync`, execute `SELECT 1`, and query privilege metadata to assert no CONNECT permission on `fleetiq_dev`. That metadata query stays on `fleetiq_test`; no connection to development is attempted. All SQL is read-only. Fixed assertion messages and replacement exceptions with no original/inner exception protect credential diagnostics; no logging provider or sensitive-data logging is enabled.

Expected private result: **1 integration test passed**. This has not yet been claimed or executed by Codex. A solution-wide `dotnet test FleetIQ.sln --no-build` now also executes this credential-dependent test; use the separate unit command for credential-free verification. These tests do not prove future schema constraints or business rules.

### VSTest artifact-directory advisory

With SDK 10.0.404 and unchanged Test SDK 17.14.1, the sandboxed unit run passed all seven tests but printed the artifact-directory fallback advisory. The identical command outside the sandbox passed without the advisory. A sandboxed repeat using a process-only `VSTEST_ARTIFACTS_BASE_DIRECTORY` also passed without it. This isolates the observed warning to the execution environment; the precise denied/default-path operation was not traced. No evidence requires replacing the test platform.

Microsoft documents private test-session directories in this SDK and notes that the warning's package-upgrade suggestion can be misleading. If the advisory occurs in a restricted environment, use the tested process-only override below. The SDK creates its private session directory; no permissions are weakened and the previous process value is restored. Do not manually set `VSTEST_ARTIFACTS_DIRECTORY`. See [Microsoft's artifact-directory guidance](https://learn.microsoft.com/en-us/dotnet/core/compatibility/containers/11/vstest-artifacts-base-directory).

```powershell
$previousArtifactBase = [Environment]::GetEnvironmentVariable('VSTEST_ARTIFACTS_BASE_DIRECTORY', 'Process')
try {
    $env:VSTEST_ARTIFACTS_BASE_DIRECTORY = Join-Path $env:TEMP 'fleetiq-vstest-artifacts'
    dotnet test tests/FleetIQ.UnitTests/FleetIQ.UnitTests.csproj --no-build
} finally {
    [Environment]::SetEnvironmentVariable('VSTEST_ARTIFACTS_BASE_DIRECTORY', $previousArtifactBase, 'Process')
}
```

Run the standard MVC template using its HTTPS launch profile:

```powershell
dotnet run --project src/FleetIQ.Web/FleetIQ.Web.csproj --launch-profile https
```

Open `https://localhost:7255` and check Home, Privacy, navigation and styling. The profile also binds `http://localhost:5243`; the template uses HTTPS redirection. A trusted local ASP.NET Core development certificate is required; the developer confirmed all six manual runtime checks passed, including resolved certificate trust. For a new Windows setup, run the following command and approve the operating-system trust prompt:

```powershell
dotnet dev-certs https --trust
```

Restart the browser if needed and verify that the warning is gone. Keep development certificates outside Git. Stop the server with Ctrl+C. Authentication is not configured; EF Core registration requires the private configuration described above. The developer confirmed all six startup/browser checks after Task 3; repeat them when runtime behavior changes.

Keep shared `appsettings.json` and `appsettings.Development.json` free of secrets. The ignore rules cover local configuration, certificates, build outputs and test artifacts; supply connection configuration through the secret mechanisms above.

## Understanding the scaffold

| Project | Purpose | Direct project references |
| --- | --- | --- |
| Domain | Future entities and fundamental rules; currently empty | None |
| Application | Future use cases and contracts; currently empty | Domain |
| Infrastructure | Minimal EF Core context and PostgreSQL registration; Identity deferred | Application, Domain |
| Web | MVC application and startup wiring | Application, Infrastructure |
| UnitTests | Configuration and DI tests; future isolated rule tests | Domain, Application, Infrastructure |
| IntegrationTests | Read-only PostgreSQL connection and login-isolation test | Infrastructure |

A solution groups projects so one command can restore, build or test them. A project reference lets C# code use another project's types; these references establish the approved boundaries. Only Web runs as an application.

`Program.cs` registers MVC and calls `AddInfrastructure(builder.Configuration)` before building the application, then sets up middleware and maps the default route. `AddInfrastructure` accepts the service collection and configuration, checks the required key, registers `FleetIQDbContext` and returns the service collection. The context constructor receives `DbContextOptions<FleetIQDbContext>` from dependency injection and passes them to the EF Core base class. A scoped instance is normally shared within one request and disposed at its end. Future authorized persistence operations will use EF Core and Npgsql to communicate with PostgreSQL; no entities, queries or database calls exist yet. This follows the [EF Core constructor and scoped registration pattern](https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/).

A request for `/` still calls `HomeController.Index()`, which returns the Home Razor view as HTML. `Privacy()` returns the Privacy view; `Error()` passes an `ErrorViewModel` with a request ID to the error view. These generated methods do not access the context.

Task 3 verification exercise: trace `Program.cs` → `AddInfrastructure` → `FleetIQDbContext` and identify where the configuration key is checked and the provider selected. After private configuration, repeat the Home/Privacy checks; record actual EF Core connectivity separately when authorized. Viva prompts: Why is the context scoped? Why does registration alone not prove connectivity? Why must Domain remain independent of EF Core?

Verification exercise: run the seven unit cases and locate their Arrange, Act and Assert sections. Trace the integration test's identity guard before its other queries. Viva prompts: Why can unit tests resolve a context without opening a connection? Why must the test password be separate from development? Why does successful test discovery provide no database-connectivity evidence?

## Engineering references

- [Requirements](docs/REQUIREMENTS.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Decisions](docs/DECISIONS.md)
- [Roadmap](docs/ROADMAP.md)
- [Progress](docs/PROGRESS.md)
- [Repository instructions](AGENTS.md)
- [Master Gameplan Rev. 1.1](docs/baseline/FleetIQ_V1_Master_Gameplan_Rev1.1.pdf)
- [Phase 01 Baseline Rev. 1.1](docs/baseline/FleetIQ_V1_Phase_01_Requirements_and_Design_Baseline_Rev1.1.pdf)

No credentials belong in this repository. All product acceptance checks remain pending implementation.
