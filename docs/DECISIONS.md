# FleetIQ V1 — Decisions

## P02.03 / Task 3 PostgreSQL test safety — 7 December 2026

Shared test-only configuration fixes localhost:5432/fleetiq_test/fleetiq_test_user with password from FLEETIQ_TEST_DB_PASSWORD only, 5-second connection/command limits, no pooling/error detail and public search path. Existing assertions are retained. New tests guard actual database/session/current identity and denied development CONNECT before transactions; they require the reviewed migration. Test IDs are unique, writes are never committed, explicit rollback uses an independent cleanup budget, and post-rollback reads confirm no synthetic users/roles/memberships remain. Savepoints handle PostgreSQL's aborted-transaction behavior after expected errors. Direct parameterized inserts intentionally bypass EF validation to prove PostgreSQL required/length/unique/FK enforcement. Error-code/constraint/column checks exclude unrelated failures; unexpected exceptions are replaced with fixed credential-safe diagnostics. Runtime evidence remains pending, not inferred from discovery.

Developer-only migration script uses restricted logins, a fixed migration ID and private password prompts. Credentials go only into isolated child environment blocks, never arguments. A platform-path allowlist removes inherited PG, connection and hosting-startup settings; non-Development mode avoids User Secrets. psql -X disables startup-file commands, explicit targets and identity checks precede migration, unexpected later history blocks accidental downgrade, and history is checked afterward. Test is the default; Development requires both test-suite-passed and explicit-authorization switches. No parent environment mutation or retained connection file. This script is prepared and syntax-reviewed, not executed by Codex; database application and procedure runtime behavior require developer verification. No migration or baseline identifier was changed.

## P02.03 / Task 2 migration tooling and physical schema — 7 December 2026

Pin dotnet-ef 10.0.15 in `.config/dotnet-tools.json` with root scope and roll-forward disabled; no global installation. Web is the startup project and privately references Microsoft.EntityFrameworkCore.Design 10.0.15 using PrivateAssets=all and the standard tooling IncludeAssets. Infrastructure owns the migration. This keeps the five production references intact and avoids a design-time factory. Official NuGet metadata confirms net10.0 Design compatibility and Relational >=10.0.15; tool and runtime patch versions align. [Design metadata](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Design/10.0.15), [tool registration](https://api.nuget.org/v3/registration5-gz-semver2/dotnet-ef/10.0.15.json).

`20261207005216_InitialIdentity` is generated without manual edits. ApplicationUser maps physically to AspNetUsers; standard supporting tables are AspNetRoles, AspNetRoleClaims, AspNetUserClaims, AspNetUserLogins, AspNetUserRoles and AspNetUserTokens. Role is a membership relationship, not a user column. User and role keys/FKs are uuid; standard claim-row IDs remain generated integers, while membership/login/token keys are composite. These framework details supplement the logical user dictionary without changing approved identifiers. Identity-dependent FKs cascade on user/role deletion; operational history entities do not exist yet and will require their approved restrictive relationships. ConcurrencyStamp is an EF concurrency token retained in snapshot/designer, not a PostgreSQL concurrency constraint.

IsActive is a required boolean with no database default; its safe inactive construction default remains application-controlled. CreatedAt is timestamptz with application UTC initialization; DeactivatedAt is nullable timestamptz. No SQL time default or seeded account/role was introduced. Offline SQL includes __EFMigrationsHistory creation and its migration bookkeeping INSERT in addition to seven Identity tables; this is not business/Identity seed data. Up only creates schema/indexes; Down drops the seven tables in dependency order and is destructive if executed. Neither direction nor generated SQL was executed. Database enforcement and permission behavior await explicitly authorized application and PostgreSQL tests.

Every design-time command uses both DOTNET_ENVIRONMENT and ASPNETCORE_ENVIRONMENT set to Production plus a process-scoped synthetic ConnectionStrings__FleetIQ with a reserved .invalid host. Prior environment values are saved/restored without printing them. This uses existing Web registration while bypassing Development User Secrets. SQL review artifacts stay in process temp storage. Migration discovery uses --no-connect; applied status cannot be established offline. Solution dependency audit covers Design and its resolved transitive dependencies; local tool registration was checked for advisories, but bundled tool binaries are not independently audited by that command.

## P02.03 / Task 1 Identity foundation — 7 December 2026

AD03/04/08/11 are implemented at model/registration level: one IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>, with base Identity mapping first. FullName is required/150; Email and NormalizedEmail are required/256; the standard EmailIndex becomes unique. Standard username/role indexes, relationships and concurrency stamps remain. PostgreSQL maps Guid keys to uuid and CreatedAt/DeactivatedAt to timestamp with time zone. Creation initializes a UUID and UTC time; deactivation is nullable. The account defaults inactive as a safe construction default; future public Employee registration must explicitly activate it server-side atomically with role assignment. Entity setters are not public input models. Framework nullable Email API is retained while persistence requires a value. No custom Role column or password implementation.

Only Microsoft.AspNetCore.Identity.EntityFrameworkCore 10.0.15 is added as a package; its net10.0 metadata requires Relational and Identity.Stores >=10.0.15. It aligns with existing EF 10.0.15 and Npgsql provider/driver 10.0.4. Infrastructure references Microsoft.AspNetCore.App for Identity cookie registration APIs; this is the installed shared framework, not an extra package or production project. No UI or migration tooling. [Official package metadata](https://www.nuget.org/packages/Microsoft.AspNetCore.Identity.EntityFrameworkCore/10.0.15).

Policy choices for developer review: unique email; password minimum 12 characters and 4 distinct characters, with digit/lowercase/uppercase/non-alphanumeric required, raising length above framework defaults while retaining framework validation and hashing. Lockout enabled for new users, 5 failures and 15 minutes: bounded repeated guessing with temporary recovery. Future sign-in must enable lockoutOnFailure and add endpoint rate limiting. No confirmed-email/account prerequisite, preserving immediate Employee access. Application cookie uses __Host-FleetIQ.Auth (root path, no Domain), HttpOnly, Secure Always and SameSite Lax. Ticket expiry is 30 minutes with sliding disabled to bound session duration; the cookie remains session-based unless a future workflow explicitly chooses persistence. Security stamp checks every 5 minutes bound ordinary stamp revalidation, but do not implement deactivation or role-change revocation by themselves. Future workflows must update stamps and reject inactive users. [Microsoft Identity configuration guidance](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-configuration?view=aspnetcore-10.0).

Web uses authentication before authorization without a fallback authorization policy; Home/Privacy remain public. Login/logout/registration, inactive-user guards, privileged-role controls, last-active-Manager transactions and endpoint authorization are deferred to their approved tasks. PostgreSQL uniqueness/constraints require migration and real database evidence; model tests are not that evidence. Standalone tests add logging services without logging providers to satisfy Identity dependencies; existing assertions are preserved. Teaching is deferred by developer instruction until after P02.06, before P03.

Approved design baseline: Phase 01 Revision 1.1, approved 2 December 2026. All implementation and runtime verification remain pending unless recorded in [PROGRESS.md](PROGRESS.md). Source page references refer to the retained [Phase 01 PDF](baseline/FleetIQ_V1_Phase_01_Requirements_and_Design_Baseline_Rev1.1.pdf). The original PDF controls in case of transcription or diagram ambiguity. Revision 1.0 is superseded.

WD01–WD13, AD01–AD16 and UI01–UI12 retain their original identifiers. The approved amendment below controls the updated maintenance and reassignment rules; the roadmap remains unchanged.

## P01.02 / DECISIONS (source p. 10)

Approved workflow decisions

| ID | Decision |
| --- | --- |
| WD01 | Managers may submit their own transport requests. |
| WD02 | Employees cannot approve, assign, reassign, execute or cancel trips. |
| WD03 | Public Employee self-registration is allowed without Manager approval; public Manager registration is prohibited. Manager-created accounts remain allowed. |
| WD04 | Protect last active Manager against deactivation or demotion. |
| WD05 | Approved trips require valid vehicle and driver assignment before starting. |
| WD06 | Record reasons for rejection and cancellation. |
| WD07 | Track future reservations separately from current operational status. |
| WD08 | Allow adjacent reservations; prohibit overlap. |
| WD09 | Check resource eligibility at assignment, reassignment and again before departure. |
| WD10 | Do not routinely delete history to bypass business rules. |
| WD11 | Completed, rejected and cancelled states are terminal in normal workflow. |
| WD12 | Identify affected future reservations; explicitly resolve maintenance conflicts by pre-departure reassignment, waiting or cancellation. |
| WD13 | After-departure cancellation records actual resource usage before releasing resources. |

Approved refinements and operational clarifications
F01, F02 and UC23 reflect immediate Employee activation. P02.05 covers registration and security testing. All
Managers have the same authority; secure bootstrap is not a permanent superior role. Two active Managers are
recommended, not mandatory. No dedicated recovery feature or Super Admin; document and verify authorized
emergency recovery during P08. Manager self-approval of own requests is allowed and audited (approved in
P01.04).
WD03 supersedes the initial no-public-registration proposal. Open registration does not prove organizational membership; rate
limiting, restricted permissions, deactivation and Manager trip approval reduce abuse risk.

## P01.03 / DECISIONS (source p. 20)

Approved architecture decisions

| ID | Decision |
| --- | --- |
| AD01 | Four production projects following Clean Architecture. |
| AD02 | One modular monolith deployment and one PostgreSQL database. |
| AD03 | UUID primary keys, including ASP.NET Core Identity. |
| AD04 | One centralized application EF Core database context. |
| AD05 | Separate TripRequest and Trip entities; unique request-to-trip relationship. |
| AD06 | Derive displayed lifecycle status from relevant records. |
| AD07 | PostgreSQL exclusion constraints, transactional validation and active-trip uniqueness prevent conflicting assignments and reassignments. |
| AD08 | UTC timestamps, configured local time, decimal arithmetic and standard measurement units. |
| AD09 | Preserve operational history and restrict destructive deletion. |
| AD10 | Append-only audit log for critical changes, including old/new resources and reason for reassignment. |
| AD11 | ASP.NET Core Identity with immediate Employee self-registration and server-controlled roles. |
| AD12 | Calculate dashboard statistics and intelligent results from operational data. |
| AD13 | Focused application contracts; no unnecessary generic repositories or abstractions. |
| AD14 | Document future tenant isolation without implementing multi-tenancy. |
| AD15 | Assigned trips may be reassigned before actual departure, keeping the same request and Trip; cancelled trips remain terminal and require a new request. |
| AD16 | License validity throughout planned trip period; revalidate before departure. |

Approved by user in P01.03 on 2 December 2026. AD07, AD10 and AD15 reflect the subsequently approved reassignment
amendment; see the addendum for atomicity and history rules.

## P01.04 / UI DECISIONS (source p. 29)

Interface standards and approved choices

| ID | Decision |
| --- | --- |
| UI01 | Professional navy, blue and light-background visual design. |
| UI02 | Responsive sidebar navigation with role-specific menus. |
| UI03 | Public Login and Create an Account screens. |
| UI04 | Separate Manager operational dashboard and Employee personal request overview. |
| UI05 | Trip actions displayed according to role and lifecycle state; Reassign available only before departure. |
| UI06 | Intelligent recommendations integrated into resource assignment. |
| UI07 | Fuel anomalies integrated into Fuel management. |
| UI08 | Confirmation for sensitive operations: role changes, cancellations, reassignment and account deactivation. |
| UI09 | Consistent form validation, empty states and error messages. |
| UI10 | Responsive and accessible interfaces using existing stack. |
| UI11 | No separate recovery interface, Super Admin role or dark-theme feature in V1. |
| UI12 | Functional and non-functional acceptance criteria become part of repository requirements baseline. |

Responsive and accessibility design
Desktop: persistent sidebar and multi-column content. Mobile: collapsible navigation and stacked content. Test
essential screens at 360, 768 and 1440 px. Labels, keyboard access, readable contrast, text-based statuses and
meaningful validation messages. Server validation and authorization remain mandatory.

Approved additional workflow decision
Manager may approve own trip request using existing Manager authority, with full audit logging. A
second-approver policy is not included. Exact visuals can be refined without altering business requirements.

## ADDENDUM / APPROVED AMENDMENT (source p. 37)

Maintenance with unknown end date
Approved by the user after P01 completion. F08, F11, BR03, UC12, WD02/09/12, AD07/10/15, WF07/08/12
and UI05/08 are clarified or amended. All original identifiers remain stable; the master roadmap is unchanged.

```text
         Existing future                   Maintenance                       Departure                        Block if still
          reservation                        begins                         revalidation                    in maintenance
```

Unknown maintenance end date
A vehicle assigned for 5 December enters maintenance on 2 December. MaintenanceRecord has ServiceDate,
status and optional actual CompletedAt; no planned end date is required. Identify all affected future reservations
and warn the Manager. Do not start maintenance while an active trip is running. Maintenance remains active until
explicitly completed. If service finishes before departure, revalidate eligibility; otherwise block departure. Do not
silently cancel or assume availability.

Approved pre-departure reassignment
A Manager may replace the vehicle, driver or both on an Assigned trip that has not departed, without a new
request. Keep the same Trip ID, TripRequest ID, approval and planned schedule. The trip stays Assigned. Validate
the entire resulting pair: capacity, license validity over the planned period, active driver, maintenance, scheduled
and actual conflicts and authorization. Do not treat the trip’s own reservation as a conflict. Recheck under
consistent locks; reserve the replacements, release the replaced resources and write the audit event in the same
transaction. Failed validation, stale state, concurrency or audit failure leaves the prior assignment unchanged.

History and fallback
Retain previous resource IDs in append-only AuditLog.Details with old/new vehicle and driver IDs, reason, actor,
timestamp and Trip ID. No extra entity or status is required. The original assignment metadata remains historical;
the Trip resource IDs represent the current assignment. No reassignment after departure or on a terminal trip. If
no replacement is eligible, retain the blocked booking until explicit resolution or cancel with reason. A cancelled
trip cannot reopen; a new request is required after cancellation.
Implementation: P04.04–P04.06 and P04.10 for checks, concurrency, interface and tests; P04.07/P04.09 for start/cancel guards;
P05.03–P05.04 for maintenance integration; P08 regression. Exact delayed-departure interval handling and acknowledgement UI
remain implementation details. No automatic rescheduling, notifications or predictive maintenance.

## P02.01 / Implementation decisions — 5 December 2026

These task-authorized implementation choices supplement the baseline; WD01–WD13, AD01–AD16 and UI01–UI12 remain unchanged.

| Record | Decision, rationale and impact |
| --- | --- |
| SDK selection | `global.json` requests `10.0.404`, `rollForward: latestFeature`, `allowPrerelease: false`. This keeps repository commands on stable .NET 10 while allowing later stable .NET 10 feature bands; it is not an exact-version lock. Actual selection on this machine is 10.0.404. Existing .NET 11.0.100 remains installed. All six projects target net10.0. |
| Solution format | Create `FleetIQ.sln` with `dotnet new sln --name FleetIQ --format sln`. Explicit traditional SLN format matches the approved layout and avoids the SDK's SLNX default. Exactly four production and two test projects are included. |
| Test scaffold boundary | Retain the SDK's stock xUnit dependencies and empty template tests only. No test project references, custom test configuration or PostgreSQL setup in Task 3; these remain for P02.02 or the scheduled feature subphase. Template passes are not FleetIQ acceptance evidence. |

## P02.02 / Task 1 dependency configuration — 7 December 2026

Infrastructure explicitly references only `Npgsql.EntityFrameworkCore.PostgreSQL` **10.0.4**. Official NuGet stable-version indexes, manifests and registration metadata were checked on 7 December 2026. This is the latest stable 10.x provider; its `net10.0` dependencies require both EF Core and Relational in **[10.0.15, 11.0.0)** and Npgsql **>= 10.0.4**. EF Core **10.0.15** is the latest stable 10.x patch, so the candidate 10.0.14 is below the provider's minimum. Core, Relational, Abstractions and Analyzers resolve together at 10.0.15; Npgsql resolves at 10.0.4. All selected packages support net10.0.

The provider already supplies the required aligned versions. No code directly uses their APIs yet, so explicit Core, Relational or driver references would be redundant. Recheck alignment when adding direct API usage or updating dependencies. Versions are explicit on direct references; no centralized package management, lock infrastructure or warning suppression was introduced. Domain and Application remain free of EF Core/Npgsql; the five direct production project references and existing xUnit dependencies are preserved. Database, context, Identity, migration and test-project configuration remain outside Task 1.

Sources: [provider manifest](https://api.nuget.org/v3-flatcontainer/npgsql.entityframeworkcore.postgresql/10.0.4/npgsql.entityframeworkcore.postgresql.nuspec), [EF Core stable-version index](https://api.nuget.org/v3-flatcontainer/microsoft.entityframeworkcore/index.json), [Relational metadata](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Relational/10.0.15), [provider stable-version index](https://api.nuget.org/v3-flatcontainer/npgsql.entityframeworkcore.postgresql/index.json). Actual verification and pending subphase work are recorded in [PROGRESS.md](PROGRESS.md).

## P02.02 / Tasks 2–3 database isolation and persistence foundation — 7 December 2026

Task 2 evidence is developer-confirmed: PostgreSQL 18.7 at localhost:5432; separate administrator-owned `fleetiq_dev` and `fleetiq_test` databases; restricted `fleetiq_dev_user` and `fleetiq_test_user` logins with separate passwords, verified logins, schema object creation within the respective database and cross-database CONNECT denied. Separate databases and credentials isolate future test activity from development. This does not change AD02's single application database design; the second database is test-only. No database privileges or server settings were inspected or changed by Codex in Task 3.

Task 3 implements AD04 with one public `FleetIQDbContext` in Infrastructure, receiving typed EF options and containing no entities or DbSets. Infrastructure's `AddInfrastructure(IServiceCollection, IConfiguration)` requires `ConnectionStrings:FleetIQ`, rejects missing/blank values using a sanitized exception, and registers the context with `AddDbContext`'s standard scoped lifetime and `UseNpgsql`. Web invokes the extension at the composition root before `Build`; MVC and middleware are preserved. No sensitive-data logging, connection opening, schema creation or migration is added. The same context will be extended for Identity in P02.03 and entities in their approved subphases.

Because Task 3 now directly uses EF Core APIs, Infrastructure adds an explicit Core 10.0.15 reference alongside the unchanged provider 10.0.4 reference. This promotes the already resolved package to a direct reference without adding a new resolved dependency; Relational remains transitive at the aligned patch. The five approved project references, framework-independent Domain/Application and test dependencies/references are unchanged.

Web's User Secrets identifier was initialized; it is non-sensitive project metadata. The developer supplies the real development connection configuration privately afterward. Development uses User Secrets; deployment supplies protected environment-specific configuration under the same key (environment variable form `ConnectionStrings__FleetIQ`). There is no credential value or fallback in the repository. Local secret storage was not read, listed or populated by Codex. Startup and actual EF Core connectivity remain pending configuration and separate verification. See [README.md](../README.md#database-setup-and-secure-configuration) for setup and teaching guidance.

## P02.02 / Task 4 test configuration — 7 December 2026

UnitTests directly references Domain, Application and Infrastructure as authorized; IntegrationTests references only Infrastructure. Each test project adds `Microsoft.Extensions.Configuration` 10.0.15 for in-memory configuration ([official metadata](https://www.nuget.org/packages/Microsoft.Extensions.Configuration/10.0.15)). This prevents tests from loading Web configuration or secret stores. Existing xUnit tooling is preserved; no fake database provider, test server, additional project or production reference is introduced.

Configuration/DI tests use synthetic non-secret values and never open a database connection. One PostgreSQL test resolves the context through the actual registration, obtains only a password from the process environment at execution time, and fixes the test endpoint/database/login in `NpgsqlConnectionStringBuilder`. Identity is its first application SQL; subsequent queries are read-only and check connectivity, a scalar query and development CONNECT privilege metadata on the test server. Bounded timeouts, no pooling, fixed assertions and sanitized replacement exceptions limit execution and avoid credential disclosure. Missing credentials fail explicitly. Discovery is credential-free; actual execution belongs to the developer's private verification. Task 3 startup/browser checks and private configuration are now developer-confirmed, separately from pending EF connectivity.

Artifact advisory investigation: the same seven unit cases pass with an advisory inside the sandbox and without one outside it, using unchanged SDK/packages. A process-only `VSTEST_ARTIFACTS_BASE_DIRECTORY` override also removes it inside the sandbox. The observed issue is environment-specific; the exact default-path/permission failure was not traced. Retain the existing test platform and document the optional process override, restoring its previous value, without global settings or permission changes. [Microsoft documents this SDK behavior](https://learn.microsoft.com/en-us/dotnet/core/compatibility/containers/11/vstest-artifacts-base-directory). Actual results and pending developer integration evidence are in PROGRESS.md; P02.02 remains in progress.

## P02.04 / Task 1 authentication ? 7 December 2026

Application owns `Identity/IAccountAuthentication`; Infrastructure's `AccountAuthentication` contains UserManager normalized-email lookup, active/lockout gates, SignInManager password sign-in (nonpersistent, lockoutOnFailure true) and sign-out. Web owns HTTP validation, antiforgery, safe redirects and presentation. A startup-generated synthetic hash uses the configured Identity PasswordHasher; rejected paths skipping password checking verify against it, reducing dominant hash timing differences without custom cryptography. Database lookups, success writes, older hash costs and network variance still differ; constant-time authentication is not claimed.

Login POST uses ASP.NET Core fixed-window limiting: 10 requests/minute per RemoteIpAddress, queue zero, HTTP 429, after routing before authentication/authorization. This bounds password-hashing work and combines with five-failure/15-minute account lockout. All POST attempts count, including invalid forms and failed antiforgery; window boundaries allow bursts. In-memory per-process limits reset on restart, are not distributed, can affect shared NAT clients and cannot prevent distributed attacks. No forwarded headers are trusted. A future proxy deployment must explicitly trust known proxies/networks, configure forwarding before limiting and reassess limits across instances.

LoginPath and AccessDeniedPath resolve to Account/Login and a public 403 endpoint. Logout is authenticated POST with antiforgery; SignOutAsync clears current browser cookies. It does not invalidate copied/stolen tickets globally. Existing thirty-minute non-sliding ticket, HTTPS-only/HttpOnly/SameSite Lax cookie and five-minute stamp validation remain. Deactivation/role-change stamp updates and session revocation remain scheduled account workflows.

Testing adds Microsoft.AspNetCore.Mvc.Testing 10.0.15 (latest compatible stable 10.x checked against official NuGet metadata; net10.0; TestHost/DependencyModel/Hosting minimum 10.0.15) and a test-to-Web reference, preserving production direction. HTTP test host explicitly uses Testing (no Development User Secrets), overrides connection configuration with the guarded fixed test connection, and removes log providers. The credential-free scenario uses only synthetic invalid connection configuration and never performs a DB operation. The PostgreSQL HTTP scenario needs one committed unique synthetic user across requests; before creation and cleanup it verifies test database/session/current login and denied development CONNECT. A finally block deletes only that UUID and verifies absence. Process termination or unavailable DB can prevent cleanup; developer review and private execution are required. Existing transactional tests remain unchanged. Official metadata: https://www.nuget.org/packages/Microsoft.AspNetCore.Mvc.Testing/10.0.15 .

P02.04 Task 1 test reliability correction: `TestDatabase.CreateConnectionString` is the single fixed-target factory, preserving PersistSecurityInfo=false. HTTP tests receive this value directly, rather than extracting it from an opened context. Host configuration providers are cleared and test DbContext configuration explicitly pinned; before any credential-dependent HTTP requests a separate host scope compares all connection settings and verifies live test identity/isolation. Only the comprehensive authentication host substitutes a no-op login limiter; the dedicated credential-free host retains the real policy and checks for rejection within a bounded submission sequence. Its connection interceptor forbids sync/async opens. Cookie assertions never pass full cookie text to xUnit assertion diagnostics. Cleanup failures are sanitized and combined with the original safe failure; UUID-targeted deletion and post-cleanup verification remain. Process-termination cleanup limitations are unchanged.


## P02.04 / Task 2 initial Manager provisioning — 7 December 2026

Use one explicitly invoked terminal command in Web and one scoped Infrastructure provisioning service. Consume the sole `--provision-initial-manager` token before ASP.NET command-line configuration; reject extra arguments, redirected terminal streams and unattended input before loading configuration. Command mode never starts the server; no HTTP surface or startup seeding is added. The developer confirms the verified fixed local development database/restricted login before credential prompts. Infrastructure performs configuration and live identity/privilege checks; no secret values are hardcoded. Deployment provisioning/recovery remains P08, as required by the approved equal-Manager/no-Super-Admin design.

Identity operations use UserManager/RoleManager and their existing EF stores on the same scoped DbContext. One READ COMMITTED transaction uses stable PostgreSQL transaction advisory key `714209824041` before any account-existence decision. READ COMMITTED ensures a waiter sees the preceding initializer's committed account. SHARE ROW EXCLUSIVE locks on users/roles/role claims additionally exclude noncooperating writers during the short initialization transaction. Any existing user, active or inactive, refuses. Exact Manager/Employee definitions may be reused; unknown names, invalid normalization/UUIDs, duplicates or existing role claims refuse without repair. All IdentityResults and persisted account/password/membership checks must pass before commit. Failure explicitly rolls back with an independent cleanup timeout; transaction disposal/connection loss releases locks. No schema change or permanent bootstrap privilege is required.

Passwords are bounded, interactively masked and confirmed; existing Identity password policy/hash apply. No password arguments, plaintext persistence or logging; command log providers are removed, output uses fixed messages/statuses and a success UUID. Managed-memory password strings are transient but cannot be guaranteed erased. Exit codes distinguish success, invocation refusal, operational failure and validation/state refusal. A lost commit acknowledgement is an operational ambiguity; never claim failure proves no account exists after an interrupted connection.

Integration classes run serially within one test process to avoid provisioning checks overlapping committed HTTP synthetic users. The concurrency test explicitly synchronizes independent connections before advisory locking. New real-PostgreSQL cases require a safely empty test user table and creation coverage requires empty roles; existing state is never cleared to manufacture that condition. Save interceptors capture only new fixture UUIDs before persistence, including failed writes, for targeted cleanup and verified absence. Fixed test target/live identity/development-CONNECT-denial guards are retained in each scope; cleanup has its own budget. Process termination can strand synthetic records and multiple test processes are unsupported against this one test database. Discovery alone was not transaction/concurrency evidence; the developer subsequently confirmed 49/49 tests passed (18 unit, 31 integration), including the new PostgreSQL cases. Existing 33 cases are preserved. No new production/test packages or projects were added by Task 2. Task 1 final developer evidence is 33/33 tests and nine browser checks. Authorized initial Manager provisioning and nine Task 3 browser checks succeeded; P02.04 was developer-approved on 9 December 2026. The live target guard does not independently validate the effective schema/migration history; the separate read-only development preflight verified public schema and InitialIdentity history in psql. Individual terminal negative cases were not separately reported as manual checks. No design change or new scope is introduced by closure; see PROGRESS.md. Education remains deferred until after P02.06.
