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

`IdentityPersistenceTests` adds 11 real PostgreSQL cases: exact migration history/seven tables, EF user/role/membership persistence and retrieval, UUID key storage, UTC creation/null deactivation, duplicate normalized email (distinct UUIDs/usernames), three required-field checks, three boundary/overflow checks, and two FK checks. Shared test configuration accepts only the test-password variable and fixes the test endpoint/login. Before any writes, each case checks actual database/session/current identity, no CONNECT on fleetiq_dev and migration history. Every write uses unique synthetic IDs inside an explicit transaction rolled back in `finally`, with an independent cleanup timeout and post-rollback absence checks for users, roles and memberships. Expected errors use savepoints to recover PostgreSQL's aborted transaction and assert SQLSTATE 23505/EmailIndex, 23502/intended column, 22001 (overflow, normally no column detail) or 23503/intended FK. Unrelated exceptions fail safely. These P02.03 tests do not commit, delete unrelated records or change schema. The existing connectivity test stays read-only with all security assertions preserved. Discovery does not read passwords or execute any cases:

```powershell
dotnet test tests/FleetIQ.IntegrationTests/FleetIQ.IntegrationTests.csproj --no-build --list-tests
```

P02.03 is verified and developer-approved. It adds the Identity foundation, reviewed InitialIdentity migration, and guarded migration procedure; the developer verified the migration in test and development databases and confirmed all 12 unit tests, 12 PostgreSQL integration tests and six final manual application checks passed. P02.04 login/logout and initial Manager provisioning are verified and developer-approved; see the final verification record in PROGRESS.md. See DECISIONS.md for policies and PROGRESS.md for evidence. Dedicated programming education resumes after P02.06 and before Phase 03.

Intelligent Fleet & Transport Management System — V1. A commercial-minded, single-organization application for approximately 5–30 vehicles. The practicum release and production acceptance are distinct.

## Status

P02.02–P02.04 are verified and developer-approved. **14/47 subphases completed (29.79%).** P02.04 final developer evidence: 49/49 automated tests, nine Task 1 and nine Task 3 browser checks, successful initial Manager provisioning and real Manager login/logout. P02.05 Employee accounts and role permissions is pending separate authorization. See [progress](docs/PROGRESS.md) for verification and Git closure status.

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

`FleetIQ.UnitTests` directly references Domain, Application and Infrastructure; `FleetIQ.IntegrationTests` directly references Infrastructure and Web (for HTTP/command coverage). Production references are unchanged. `DependencyInjectionTests` has seven cases: missing configuration, four null/empty/whitespace inputs, Npgsql registration with a closed connection, and context identity within/across scopes. They use an in-memory synthetic configuration with a reserved `.invalid` endpoint, never Web configuration or a database. The scoped service is shared within one scope and differs between scopes; resolving it from the root is rejected with scope validation enabled.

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

Restart the browser if needed and verify that the warning is gone. Keep development certificates outside Git. Stop the server with Ctrl+C. Identity authentication services are configured, with Account/Login and POST-only Account/Logout; EF Core registration requires the private configuration described above. The developer confirmed all six startup/browser checks after Task 3; repeat them when runtime behavior changes.

Keep shared `appsettings.json` and `appsettings.Development.json` free of secrets. The ignore rules cover local configuration, certificates, build outputs and test artifacts; supply connection configuration through the secret mechanisms above.

## Understanding the scaffold

| Project | Purpose | Direct project references |
| --- | --- | --- |
| Domain | Future entities and fundamental rules; currently empty | None |
| Application | Authentication contract; future use cases | Domain |
| Infrastructure | Identity context, authentication and initial Manager persistence | Application, Domain |
| Web | MVC login/logout, middleware and explicit provisioning terminal command | Application, Infrastructure |
| UnitTests | Configuration, DI, Identity policy/model and provisioning input checks | Domain, Application, Infrastructure |
| IntegrationTests | PostgreSQL constraints/transactions/concurrency, HTTP and command checks | Infrastructure, Web |

A solution groups projects so one command can restore, build or test them. A project reference lets C# code use another project's types; these references establish the approved boundaries. Only Web runs as an application.

`Program.cs` checks the explicit provisioning switch first. Ordinary startup registers MVC and Infrastructure, then builds the middleware and routes. `AddInfrastructure` checks the required connection key and registers the scoped `FleetIQDbContext`, Identity stores and services. The context receives typed options and is shared by services within a request or command scope. Authentication and provisioning use the existing Identity tables through EF Core and Npgsql. Service registration alone performs no database work or seeding. See the [EF Core constructor and scoped registration pattern](https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/).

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

No credentials belong in this repository. Verified feature evidence and remaining product acceptance checks are tracked in PROGRESS.md.

## P02.04 Task 1 verification

Login: `Controllers/AccountController.cs`, `Models/Account/LoginInput.cs`, `Views/Account/Login.cshtml`, `wwwroot/js/login.js`; authentication contract in Application/Identity, Identity implementation in Infrastructure/Identity. No registration link or account provisioning is added. GET `/Account/AccessDenied` returns 403; GET logout is unavailable. Login POST permits 10 requests per direct client IP per minute, queue zero, then 429. Forwarded IP headers are ignored; trusted reverse-proxy configuration and deployment-specific tuning remain required. Fixed-window limits are process-local and shared-IP clients share quota. Generic errors plus Identity hashing on rejected early paths reduce enumeration risk without guaranteeing equal timing.

Before private execution, review `Identity/LoginHttpTests.cs`: the PostgreSQL scenario commits one unique synthetic UUID user to span HTTP request scopes, checks actual test login/database and denied development CONNECT before writes, then deletes only that UUID in finally and verifies absence. It never connects to development. Process termination or database failure can strand that test-only record; review failure output privately and remove only the identified synthetic fixture if necessary. No permanent seed account is created. Test host uses Testing, explicit test connection and no logging providers; no development User Secrets. Existing password mechanism remains `FLEETIQ_TEST_DB_PASSWORD` supplied privately. Task 1 totals were **13 unit + 20 integration = 33 cases**, all subsequently confirmed passing by the developer. Seven of those integration cases are credential-free HTTP coverage, including ReturnUrl regressions. Current Task 2 totals and private-run prerequisites are below.

All nine Task 1 manual browser checks passed, as confirmed by the developer: Home/Privacy regression, Login responsiveness, labels/keyboard/show-hide, validation, generic failures, local redirects, secure session cookie and post-logout navigation. Current browser logout clears its cookie; copied tickets remain subject to normal expiry/stamp validation, not immediate global revocation. Initial Manager provisioning and final browser verification are complete; see Task 2 below and PROGRESS.md. Programming lessons and viva preparation remain deferred until after P02.06 and before Phase 03.

Task 1 test safeguards: the fixed connection string is constructed centrally and supplied directly to the HTTP host. Inherited configuration is cleared; the actual host context checks its complete connection settings before connecting and verifies test database/login/isolation before credential-dependent HTTP requests. The credential-free test has a connection-blocking interceptor and verifies zero attempted opens. Cookie/DB/cleanup failure diagnostics are sanitized; cleanup retains the original safe failure and reports the synthetic UUID if deletion fails. The longer PostgreSQL authentication scenario bypasses rate limiting only in its test host; the dedicated credential-free HTTP scenario verifies the unchanged production policy. Task 1 final developer execution passed all 33 cases (0 failed/skipped, 5.3 seconds). Process-termination cleanup limitations remain as described above.


## Initial Manager provisioning (P02.04 Task 2)

Developer-operated command, from `D:\Development\FleetIQ` in a real interactive terminal:

```powershell
dotnet run --project src/FleetIQ.Web/FleetIQ.Web.csproj --launch-profile https -- --provision-initial-manager
$LASTEXITCODE
```

This is the one-time initialization procedure for an empty development database. **The current development Manager has already been provisioned successfully by the developer; do not run it again.** Codex did not provision an account. Use the existing private Development connection configuration; do not print or inspect secrets. No password or extra command-line option is accepted. The executable removes its sole bare switch before ASP.NET configuration parsing, so the existing HTTPS profile works without treating the switch as a key needing a value. Command mode builds services but never starts HTTP. Ordinary startup does not seed users or roles.

The command first refuses redirected input/output/error or a noninteractive session, then requires Development. Infrastructure checks the configured localhost:5432 / fleetiq_dev / fleetiq_dev_user target and live database/session/current identities, restricted login flags, no database-owner membership and denied CONNECT on fleetiq_test. These are read-only checks before writes. Only the non-secret fixed target is displayed. Type exactly `PROVISION fleetiq_dev` to authorize initialization, then enter full name (150 characters maximum), valid email (256 maximum), password and matching confirmation. Password input displays asterisks; input is bounded to 1024 characters. Use at least 12 characters, four distinct characters, upper/lowercase, a digit and a symbol under the existing Identity policy. Backspace edits; Escape or Ctrl+C cancels. Do not redirect, pipe, record credentials or put them in shell arguments/history. Plaintext exists transiently in managed memory; no guaranteed memory erasure is claimed. Command-mode log providers are removed and diagnostics never include Identity descriptions, exception details or credentials.

Only an empty user table permits initialization, including when all existing accounts are inactive. Only exact approved Manager/Employee definitions with correct normalization, nonempty UUIDs and no role claims may be reused. Unexpected configuration refuses rather than repairs. UserManager and RoleManager share the scoped DbContext. One READ COMMITTED transaction acquires PostgreSQL advisory lock `714209824041` before checking accounts, then SHARE ROW EXCLUSIVE table locks on users/roles/role claims. It creates missing approved roles, creates an active UUID/UTC user, assigns exactly Manager and verifies persisted account, password hash and membership before commit. All IdentityResults are checked; failures roll back with an independent cleanup budget. Locks release at transaction end. Initialization confers ordinary Manager authority only; this command cannot reset, promote, reactivate or recover an existing account. Deployment configuration and authorized recovery procedures remain P08 work.

Exit codes: **0** verified committed success; **2** invalid invocation, noninteractive/environment refusal or cancelled confirmation; **3** target/database/operational failure (including Escape); **4** validation, existing account or unexpected role refusal. After an operational error or interrupted connection, privately check state before retrying; a lost commit acknowledgement can leave a committed account despite no success report. No HTTP listener should appear in command mode. The exact launch-profile invocation reached the unattended-input refusal in Codex; the no-build variant confirmed application exit code 2. That unattended check alone did not verify interactive provisioning; the developer subsequently reported successful authorized interactive provisioning.

Task 2 credential-free verification passed: restore, build (0 warnings/errors), **18 unit tests** and **nine command/HTTP tests**, none failed/skipped. All original 33 cases remain; discovery finds **31 integration cases / 49 total with units**. Package audit found no known vulnerable packages. Run the safe checks without supplying credentials:

```powershell
dotnet restore FleetIQ.sln
dotnet build FleetIQ.sln --no-restore
dotnet test tests/FleetIQ.UnitTests/FleetIQ.UnitTests.csproj --no-build
dotnet test tests/FleetIQ.IntegrationTests/FleetIQ.IntegrationTests.csproj --no-build --filter 'FullyQualifiedName~WithoutDatabase|FullyQualifiedName~PublicSecuritySurface|FullyQualifiedName~InitialManagerCommandTests'
dotnet test tests/FleetIQ.IntegrationTests/FleetIQ.IntegrationTests.csproj --no-build --list-tests
dotnet package list --project FleetIQ.sln --vulnerable --include-transitive
git diff --check
git status --short
```

Before any private full integration run, review `Identity/InitialManagerProvisioningTests.cs` and its committed synthetic fixtures. Nine new PostgreSQL cases were discovered by Codex and subsequently passed in the developer’s full private 49-test run. They require an empty test user table; creation coverage also requires an empty role table. Existing approved roles may otherwise be reused, and no existing accounts/roles are cleared to obtain a passing state. Failure-injection coverage rolls back account and role writes; the concurrency case synchronizes two independent scopes immediately before advisory locking and expects one success plus one existing-account refusal. All test classes are serialized to avoid overlap with the existing HTTP fixture; run only one test process against fleetiq_test. Fixed connection settings and live test identity/isolation guards precede writes in every scope. A save interceptor records only added synthetic user/role UUIDs, including failed writes; finally cleanup deletes only captured UUIDs and verifies users/roles/memberships are absent. Process termination can strand committed synthetic records; cleanup failure reports only their UUIDs for narrow private review. Never clear tables or use fleetiq_dev for tests. The existing private password procedure above remains unchanged.

Final developer verification (9 December 2026): all 49 tests passed (18 unit, 31 integration; 0 failed/skipped, 21.1 seconds). Read-only development preflight confirmed the intended database/login, public schema, initial migration and empty account/role state. Authorized provisioning reported verified committed success. Nine final browser checks passed, including login, refresh, logout, invalid password and successful re-login. P02.04 is verified and approved. Individual interactive negative cases were not separately reported; automated tests and source review remain the supporting evidence. Do not repeat live provisioning. Account-management safeguards remain P02.05, with P02.06 and P08 work deferred as scheduled. Dedicated education resumes after P02.06 and before Phase 03.
