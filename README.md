# FleetIQ

Intelligent Fleet & Transport Management System — V1. A commercial-minded, single-organization application for approximately 5–30 vehicles. The practicum release and production acceptance are distinct.

## Status

P00 and P01 are complete at their respective verification levels. P02.01 Task 3 provides the six-project solution scaffold and approved references. P02.01 remains in progress pending GitHub synchronization and explicit developer approval. No FleetIQ business features or database are implemented. See [progress](docs/PROGRESS.md) for actual verification results.

## Stack and layout

C#, .NET 10 LTS, ASP.NET Core MVC, PostgreSQL, EF Core, Identity, Razor, Bootstrap, Chart.js and xUnit. One modular monolith; one deployable Web application.

- `FleetIQ.sln` — traditional Visual Studio solution format
- `src/FleetIQ.Domain`, `src/FleetIQ.Application`, `src/FleetIQ.Infrastructure`, `src/FleetIQ.Web`
- `tests/FleetIQ.UnitTests`, `tests/FleetIQ.IntegrationTests`
- `docs/` — engineering documentation and retained baselines.

## Development setup

Workspace: `D:\Development\FleetIQ`. Install .NET SDK 10.0.404; VS Code with C# and C# Dev Kit is the agreed editor setup. `global.json` selects stable SDK 10.0.404 with `latestFeature` roll-forward (a later stable .NET 10 feature band may be selected if installed); prerelease selection is disabled. Both 10.0.404 and 11.0.100 were found installed; repository commands select 10.0.404. The .NET 11 installation is preserved.

PostgreSQL 18.7 / pgAdmin 4 and Git 2.56.1.windows.1 were previously developer-reported. Database configuration is deferred to P02.02. Do not reuse the practice repository. Run each command separately in PowerShell from the repository root:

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
dotnet test FleetIQ.sln --no-build
```

Restore needs access to NuGet for the stock xUnit packages. Each test project currently contains one empty generated `Test1` method. Passing these tests verifies test discovery/execution only; no FleetIQ business-rule, database or acceptance tests exist yet. Test references and PostgreSQL integration setup are deferred.

Run the standard MVC template using its HTTPS launch profile:

```powershell
dotnet run --project src/FleetIQ.Web/FleetIQ.Web.csproj --launch-profile https
```

Open `https://localhost:7255` and check Home, Privacy, navigation and styling. The profile also binds `http://localhost:5243`; the template uses HTTPS redirection. A trusted local ASP.NET Core development certificate is required; the developer confirmed all six manual runtime checks passed, including resolved certificate trust. For a new Windows setup, run the following command and approve the operating-system trust prompt:

```powershell
dotnet dev-certs https --trust
```

Restart the browser if needed and verify that the warning is gone. Keep development certificates outside Git. Stop the server with Ctrl+C. No authentication or database is configured.

Keep shared `appsettings.json` and `appsettings.Development.json` free of secrets. The ignore rules cover local configuration, certificates, build outputs and test artifacts; use protected secret storage when configuration is introduced in its scheduled task.

## Understanding the scaffold

| Project | Purpose | Direct project references |
| --- | --- | --- |
| Domain | Future entities and fundamental rules; currently empty | None |
| Application | Future use cases and contracts; currently empty | Domain |
| Infrastructure | Future persistence and Identity; currently empty | Application, Domain |
| Web | MVC application and startup wiring | Application, Infrastructure |
| UnitTests | Stock xUnit scaffold for future isolated rule tests | None |
| IntegrationTests | Stock xUnit scaffold for future integrated tests | None |

A solution groups projects so one command can restore, build or test them. A project reference lets C# code use another project's types; these references establish the approved boundaries. Only Web runs as an application.

`Program.cs` registers MVC, builds the application, sets up middleware and maps the default route. A request for `/` calls `HomeController.Index()`, which returns the Home Razor view as HTML. `Privacy()` returns the Privacy view; `Error()` passes an `ErrorViewModel` with a request ID to the error view. These are generated template classes and methods. There are no FleetIQ business rules or database calls.

Verification exercise: run the application, visit Home and Privacy, then match each page to its controller method and view file. Viva prompts: What is the difference between a solution and a project? Why does Domain have no references? Why do two passing empty tests provide no business-rule evidence?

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
