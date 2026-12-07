# FleetIQ

## Developer-operated migration application and PostgreSQL tests (P02.03 Task 3)

The reviewed migration and all prior implementation changes are preserved. The developer executed the guarded procedure privately and verified InitialIdentity in both databases. The procedure below records the approved operating steps; Codex did not apply a migration or access credentials. Restore the repository-local tooling and build from `D:\Development\FleetIQ` first:

```powershell
dotnet tool restore
dotnet restore FleetIQ.sln
dotnet build FleetIQ.sln --no-restore
```

Stop if any command fails. Review [Apply-InitialIdentity.ps1](scripts/Apply-InitialIdentity.ps1), then apply **only 20261207005216_InitialIdentity to test first**:

```powershell
.\scripts\Apply-InitialIdentity.ps1 -Target Test
```

The script defaults to PostgreSQL 18's `C:\Program Files\PostgreSQL\18\bin\psql.exe`; supply `-PsqlPath` with the installed executable if different. It privately prompts for fleetiq_test_user's password. Explicit localhost:5432/fleetiq_test/login arguments, identity and isolation preflight, clean child environments, Production mode, public search path, no password arguments, psql -X/ON_ERROR_STOP and fixed migration targeting prevent inherited configuration or User Secrets from redirecting the operation. Unexpected migration history stops the procedure to avoid downgrading. It stops on errors without printing underlying credential-bearing diagnostics. After application it repeats identity checks and verifies the exact migration-history ID and EF 10.0.15 version. Success prints that verification; it does not imply the integration suite passed. Parent environment is never changed; child-only secrets are discarded and script password references are cleared.

Run the full integration suite privately next, using a fresh password prompt. This process-only test setting is restored afterward without printing any previous value:

```powershell
$previousTestPassword = [Environment]::GetEnvironmentVariable('FLEETIQ_TEST_DB_PASSWORD', 'Process')
$privateTestPassword = Read-Host 'Password for fleetiq_test_user' -AsSecureString
try {
    $env:FLEETIQ_TEST_DB_PASSWORD = ([System.Net.NetworkCredential]::new('', $privateTestPassword)).Password
    dotnet test tests/FleetIQ.IntegrationTests/FleetIQ.IntegrationTests.csproj --no-build
    if ($LASTEXITCODE -ne 0) { throw 'Integration verification failed; stop before development migration.' }
} finally {
    [Environment]::SetEnvironmentVariable('FLEETIQ_TEST_DB_PASSWORD', $previousTestPassword, 'Process')
    $previousTestPassword = $null
    $privateTestPassword.Dispose()
}
```

The developer-confirmed result was **12 integration cases passed, none skipped**. Together with **12 unit cases**, the final developer run was **24 passed, 0 failed, 0 skipped (3.8 seconds)**. Missing credentials or migration cause sanitized failures. Do not include credentials in shared output or use development credentials for tests.

The development target is a separate operation and requires passing test evidence and explicit developer authorization. The developer confirmed both prerequisites and verified the development migration. Its exact invocation is:

```powershell
.\scripts\Apply-InitialIdentity.ps1 -Target Development -TestSuitePassed -DevelopmentAuthorized
```

The switches declare those prerequisites; the script does not infer them from elapsed time or run tests automatically. This invocation prompts for fleetiq_dev_user's separate password, fixes fleetiq_dev on localhost:5432, verifies its identity and migration history, and uses the same isolated process configuration. Neither target is executed automatically at application startup or by tests. The developer verified test and development migration status and PostgreSQL constraints; no open migration-procedure blocker was reported.

`IdentityPersistenceTests` adds 11 real PostgreSQL cases: exact migration history/seven tables, EF user/role/membership persistence and retrieval, UUID key storage, UTC creation/null deactivation, duplicate normalized email (distinct UUIDs/usernames), three required-field checks, three boundary/overflow checks, and two FK checks. Shared test configuration accepts only the test-password variable and fixes the test endpoint/login. Before any writes, each case checks actual database/session/current identity, no CONNECT on fleetiq_dev and migration history. Every write uses unique synthetic IDs inside an explicit transaction rolled back in `finally`, with an independent cleanup timeout and post-rollback absence checks for users, roles and memberships. Expected errors use savepoints to recover PostgreSQL's aborted transaction and assert SQLSTATE 23505/EmailIndex, 23502/intended column, 22001 (overflow, normally no column detail) or 23503/intended FK. Unrelated exceptions fail safely. No test commits, deletes unrelated records or changes schema. The existing connectivity test stays read-only with all security assertions preserved. Discovery does not read passwords or execute any cases:

```powershell
dotnet test tests/FleetIQ.IntegrationTests/FleetIQ.IntegrationTests.csproj --no-build --list-tests
```

P02.03 is verified and developer-approved. It adds the Identity foundation, reviewed InitialIdentity migration, and guarded migration procedure; the developer verified the migration in test and development databases and confirmed all 12 unit tests, 12 PostgreSQL integration tests and six final manual application checks passed. Authentication middleware is configured, while login/logout and account workflows are scheduled for P02.04 and later. See DECISIONS.md for policies and PROGRESS.md for evidence. Dedicated programming education resumes after P02.06 and before Phase 03.

Intelligent Fleet & Transport Management System — V1. A commercial-minded, single-organization application for approximately 5–30 vehicles. The practicum release and production acceptance are distinct.

## Status

P02.02 and P02.03 are verified and developer-approved. Next: **P02.04 — Implement login, logout and initial Manager account** (not started). No login/logout or account-management workflows exist yet. See [progress](docs/PROGRESS.md) for evidence.

## Local migration tooling and offline review

Repository-local dotnet-ef and the private Web `Microsoft.EntityFrameworkCore.Design` dependency are pinned to **10.0.15**, matching EF Core. Infrastructure owns **20261207005216_InitialIdentity** and its generated designer/snapshot under `Persistence/Migrations`. The migration creates the seven standard Identity tables; the SQL script also includes EF migration-history bookkeeping. The developer applied and verified the migration in both databases; the commands below document local tooling and offline review. Restore and verify the local tool from the repository root:

```powershell
dotnet tool restore
dotnet ef --version
```

The following are the exact generation/review commands used. **The migration already exists; do not repeat the `migrations add` line for ordinary review.** For review only, omit that line and retain script/model/discovery commands. These commands generate files or inspect the compiled model without contacting a real database. The `.invalid` endpoint is synthetic and contains no password. Both environment names are explicitly non-Development to avoid User Secrets; prior process values are restored without being displayed.

```powershell
$keys = @('DOTNET_ENVIRONMENT','ASPNETCORE_ENVIRONMENT','ConnectionStrings__FleetIQ')
$prior = @{}
foreach ($key in $keys) {
    $prior[$key] = [Environment]::GetEnvironmentVariable($key, 'Process')
}
try {
    $env:DOTNET_ENVIRONMENT = 'Production'
    $env:ASPNETCORE_ENVIRONMENT = 'Production'
    $env:ConnectionStrings__FleetIQ = 'Host=migration-review.invalid;Database=synthetic;Username=synthetic;Timeout=1;Command Timeout=1'
    dotnet ef migrations add InitialIdentity --project src/FleetIQ.Infrastructure --startup-project src/FleetIQ.Web --context FleetIQDbContext --output-dir Persistence/Migrations
    if ($LASTEXITCODE -ne 0) { throw 'Migration generation failed' }
    dotnet ef migrations script 0 InitialIdentity --project src/FleetIQ.Infrastructure --startup-project src/FleetIQ.Web --context FleetIQDbContext --output "$env:TEMP/FleetIQ-InitialIdentity-review.sql"
    if ($LASTEXITCODE -ne 0) { throw 'SQL generation failed' }
    dotnet ef migrations has-pending-model-changes --project src/FleetIQ.Infrastructure --startup-project src/FleetIQ.Web --context FleetIQDbContext
    if ($LASTEXITCODE -ne 0) { throw 'Pending model check failed' }
    dotnet ef migrations list --no-connect --project src/FleetIQ.Infrastructure --startup-project src/FleetIQ.Web --context FleetIQDbContext
    if ($LASTEXITCODE -ne 0) { throw 'Migration discovery failed' }
    Get-Content -Raw "$env:TEMP/FleetIQ-InitialIdentity-review.sql"
} finally {
    foreach ($key in $keys) {
        [Environment]::SetEnvironmentVariable($key, $prior[$key], 'Process')
    }
}
```

The SQL is for offline review only; never execute it without separate authorization. Applied status is intentionally unavailable in `--no-connect` discovery. `Down` would drop the seven Identity tables; it was reviewed but not executed. PostgreSQL uniqueness, nullability, FKs and timestamp behavior were verified through the approved integration run. No database update command is part of this review procedure.

## Stack and layout

C#, .NET 10 LTS, ASP.NET Core MVC, PostgreSQL, EF Core, Identity, Razor, Bootstrap, Chart.js and xUnit. One modular monolith; one deployable Web application.

- `FleetIQ.sln` — traditional Visual Studio solution format
- `src/FleetIQ.Domain`, `src/FleetIQ.Application`, `src/FleetIQ.Infrastructure`, `src/FleetIQ.Web`
- `tests/FleetIQ.UnitTests`, `tests/FleetIQ.IntegrationTests`
- `docs/` — engineering documentation and retained baselines.

## Development setup

Workspace: `D:\Development\FleetIQ`. Install .NET SDK 10.0.404; VS Code with C# and C# Dev Kit is the agreed editor setup. `global.json` selects stable SDK 10.0.404 with `latestFeature` roll-forward (a later stable .NET 10 feature band may be selected if installed); prerelease selection is disabled. Both 10.0.404 and 11.0.100 were found installed; repository commands select 10.0.404. The .NET 11 installation is preserved.

PostgreSQL 18.7 / pgAdmin 4 and Git 2.56.1.windows.1 were previously developer-reported. The P02.02 test database connectivity check passed in the developer's final run; direct development EF connectivity remains untested. Do not reuse the practice repository. Run each command separately in PowerShell from the repository root:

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

Restore needs access to NuGet for the Infrastructure provider and xUnit packages. Infrastructure references `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.4 and, since Task 3 directly uses its APIs, `Microsoft.EntityFrameworkCore` 10.0.15. Relational, Abstractions and Analyzers resolve at 10.0.15; the Npgsql driver resolves at 10.0.4. See [dependency selection](docs/DECISIONS.md#p0202--task-1-dependency-configuration--7-december-2026). Both test projects add only `Microsoft.Extensions.Configuration` 10.0.15 for isolated in-memory configuration; xUnit tooling is unchanged. The empty template tests have been replaced. Unit tests exercise configuration, dependency injection and Identity model/security policies (12 cases); the integration test verifies real connectivity and login isolation when run privately. Business-rule, schema, transaction and concurrency tests remain for their approved features.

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

The developer privately configured the key and confirmed all six application startup/browser regression checks after P02.03. Missing/blank-configuration behavior is verified by unit tests. The developer verified Identity migrations in both databases and passed the PostgreSQL integration suite; passing a build or loading Home alone does not prove database connectivity.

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

The original connectivity integration test resolves the actual registered `FleetIQDbContext`. `NpgsqlConnectionStringBuilder` fixes localhost:5432, `fleetiq_test` and `fleetiq_test_user`, with 5-second connection/command timeouts, a 30-second cancellation limit and pooling disabled. After opening, its first application SQL verifies database, session login and current login. Only after those checks does it confirm `CanConnectAsync`, execute `SELECT 1`, and query privilege metadata to assert no CONNECT permission on `fleetiq_dev`. That metadata query stays on `fleetiq_test`; no connection to development is attempted. All SQL in this existing connectivity test is read-only; the new persistence tests use rolled-back transactions as described above. Fixed assertion messages and replacement exceptions with no original/inner exception protect credential diagnostics; no logging provider or sensitive-data logging is enabled.

P02.02 developer-confirmed result: **1 integration test passed**. It was not executed again during P02.03 Task 1; only discovery was repeated. A solution-wide `dotnet test FleetIQ.sln --no-build` now also executes this credential-dependent test; use the separate unit command for credential-free verification. These tests do not prove future schema constraints or business rules.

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

Restart the browser if needed and verify that the warning is gone. Keep development certificates outside Git. Stop the server with Ctrl+C. Identity authentication services are configured, with no login endpoints yet; EF Core registration requires the private configuration described above. The developer confirmed all six startup/browser checks after Task 3; repeat them when runtime behavior changes.

Keep shared `appsettings.json` and `appsettings.Development.json` free of secrets. The ignore rules cover local configuration, certificates, build outputs and test artifacts; supply connection configuration through the secret mechanisms above.

## Understanding the scaffold

| Project | Purpose | Direct project references |
| --- | --- | --- |
| Domain | Future entities and fundamental rules; currently empty | None |
| Application | Future use cases and contracts; currently empty | Domain |
| Infrastructure | Central Identity context and PostgreSQL/Identity registration | Application, Domain |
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
