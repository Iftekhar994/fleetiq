# FleetIQ repository instructions

## Authority and scope

- Read `docs/PROGRESS.md`, `docs/ROADMAP.md`, `docs/REQUIREMENTS.md`, `docs/ARCHITECTURE.md` and `docs/DECISIONS.md` before implementation. Inspect existing code and Git status before edits.
- Retained source PDFs in `docs/baseline/`: Master Gameplan Rev. 1.1 governs roadmap and engineering standards; Phase 01 Rev. 1.1 governs approved detailed design, including the pre-departure reassignment amendment. Do not use Rev. 1.0. Resolve discrepancies with the developer; never silently revise approved IDs or requirements.
- Work on one authorized subphase and meaningful task at a time. Do not begin the next subphase without verification and explicit approval. No V2 expansion. Limited scope, high quality, efficient execution.
- C#, .NET 10 LTS, ASP.NET Core MVC, Clean Architecture, modular monolith, PostgreSQL, EF Core, ASP.NET Core Identity, Razor, Bootstrap, Chart.js, native C# algorithms and xUnit. Four production projects and two test projects only. Feature-oriented modules inside existing projects; no speculative dependencies or patterns.

## Engineering rules

- Direct production references: Domain: none; Application: Domain; Infrastructure: Application and Domain; Web: Application and Infrastructure. No direct business workflows from controllers to DbContext. Domain is framework-independent. Keep Identity user class in Infrastructure.
- Enforce server-side authorization and ownership, validation, concurrency protection, constraints, atomicity and history preservation. Never trust UI or user input to assign privileges. No public Manager registration; public Employee accounts active immediately. Protect last active Manager transactionally. Follow the approved maintenance and reassignment amendment and associated acceptance criteria.
- Never expose or commit secrets, passwords or credentials. No destructive actions, database configuration changes, force pushes, or migration execution without explicit authorization. Use restricted permissions and human approval; preserve existing functionality. Do not touch the separate practice repository.
- Maintain audit and logging requirements without sensitive information. Test with each feature, including real PostgreSQL integration tests for constraints, transactions and concurrency when applicable. No fake pass claims. Review migrations; use environment-specific configuration and protected secrets. Preserve accessibility, HTTPS, monitoring and recovery requirements.

## Workflow and teaching

- Report the plan, exact changed files, commands, actual build/test outcomes, manual checks, limitations and blockers. Stop on blocking errors; do not advance or mark completion without evidence. Document pending checks distinctly. Keep one concise completion record per verified subphase, and commit verified work at the approved checkpoint.
- Group related implementation, build, test and documentation operations into focused Codex tasks, using standard speed and an available model/effort suited to complexity. Avoid separate Codex calls solely for routine completion records. Multiline PowerShell commands are supported; keep commands individually copyable where useful. Explain code to a beginner: purpose, classes, methods, input/output, business rules, and verification exercise. Provide viva questions at meaningful checkpoints. Do not presume learning mastery from compilation.
- Keep README and engineering docs accurate; update engineering documents only when their relevant content changes. Maintain one concise completion record per verified subphase. Record decisions with rationale, date and impact; preserve original identifiers. Git history and progress records, not chat memory, are the continuity source. These workflow refinements preserve all engineering, security, verification and approval requirements. Do not claim deployment or production readiness without the approved release evidence.

Master Gameplan Rev. 1.1 pp. 9–14 contains the full mandatory implementation protocol, quality gates, learning plan, enterprise boundaries and release acceptance. Those standards remain binding in addition to this operational summary.

## Mandatory quality gates (Master Gameplan Rev. 1.1, p. 11)

| Phase | Required emphasis |
|---|---|
| P00–P01 | Reproducible setup, permission matrix, workflow, constraints and acceptance tests |
| P02–P03 | Secure identity, dependency direction, reviewed migrations, validation and access tests |
| P04 | Atomic assignment, concurrent booking tests, lifecycle and actual departure/completion checks |
| P05–P06 | Decimal costs, refill intervals, data consistency, authorized reports and usable UI |
| P07 | Deterministic scoring, controlled anomaly evaluation and insufficient-data behavior |
| P08 | Release review, real-user pilot, backup restoration and operational handover |

A subphase requires relevant test and manual-check evidence; any unverified work must be recorded explicitly as pending. Never claim production readiness from architecture alone. No high/critical unresolved security or integrity defect may be accepted for release.
