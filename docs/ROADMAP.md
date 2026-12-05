# FleetIQ V1 — Roadmap

Master Development Gameplan Revision 1.1. [Original PDF](baseline/FleetIQ_V1_Master_Gameplan_Rev1.1.pdf). The Phase 01 Revision 1.1 amendment does not change the roadmap. Status is tracked in [PROGRESS.md](PROGRESS.md). Ten-week schedule is indicative; gates control release.

## P00. Environment setup

Week 1 – prepare the computer; no production features yet.

- **P00.01** — Check operating system and existing software.

- **P00.02** — Install VS Code, C# Dev Kit and .NET SDK.

- **P00.03** — Install PostgreSQL and pgAdmin.

- **P00.04** — Install Git and configure GitHub.

- **P00.05** — Configure Codex and the AI-assisted development workflow.

- **P00.06** — Create and run a practice ASP.NET Core MVC application.

**Completion checkpoint. Run a basic web application, access PostgreSQL and use Git. Install software individually** according to the actual operating system.

## P01. Requirements engineering and design

Week 2 – agree on the system before implementing it.

- **P01.01** — Finalize project scope, objectives and functional requirements.

- **P01.02** — Define user roles, use cases and business workflows.

- **P01.03** — Design database ERD and application architecture.

- **P01.04** — Design interface wireframes and acceptance criteria.

**Completion checkpoint. Requirements, database design, user permissions and interface structure are agreed upon.**

## P02. Project foundation and authentication

Week 3 – establish the actual FleetIQ codebase.

- **P02.01** — Create Git repository and solution architecture.

- **P02.02** — Configure dependencies, PostgreSQL, EF Core and test projects.

- **P02.03** — Configure ASP.NET Core Identity and database migrations.

- **P02.04** — Implement login, logout and initial manager account.

- **P02.05** — Implement employee accounts and role permissions.

- **P02.06** — Create shared interface layout, error handling and basic audit history.

**Completion checkpoint. FleetIQ runs locally, connects to the database and supports secure manager and employee login.** Milestone: v0.1.

## P03. Vehicle and driver management

Week 4 – register and manage fleet resources.

- **P03.01** — Create vehicle entity, migration and business rules.

- **P03.02** — Implement vehicle registration, editing and listing.

- **P03.03** — Implement vehicle search and status management.

- **P03.04** — Create driver entity and implement driver management.

- **P03.05** — Implement license validity checks and test both modules.

**Completion checkpoint. Managers can register and manage vehicles and drivers. Milestone: v0.2.**

## P04. Trip management

Weeks 5–6 – complete the primary end-to-end business workflow.

### P04A. Requests

- **P04.01** — Create trip request entities and database migration.

- **P04.02** — Implement employee trip request form and request history.

- **P04.03** — Implement manager approval and rejection.

### P04B. Assignment

- **P04.04** — Implement vehicle and driver eligibility checking.

- **P04.05** — Implement scheduling conflict detection and concurrency protection.

- **P04.06** — Implement manual assignment interface.

### P04C. Execution

- **P04.07** — Implement trip start and departure records.

- **P04.08** — Implement trip completion and mileage calculations.

- **P04.09** — Implement cancellation and resource availability updates.

- **P04.10** — Test the complete trip workflow.

**Completion checkpoint. An employee can request a vehicle; the manager can approve, assign, start and complete the trip.** Milestone: v0.3, the working MVP.

## P05. Fuel and basic maintenance

Week 7 – record essential operating costs and vehicle servicing.

- **P05.01** — Create fuel records and fuel purchase form.

- **P05.02** — Implement fuel history, expenditure and efficiency calculations.

- **P05.03** — Implement basic maintenance records and servicing status.

- **P05.04** — Connect maintenance with vehicle availability and test calculations.

**Completion checkpoint. Managers can monitor fuel purchases, record service and prevent vehicles undergoing** maintenance from being assigned. Milestone: v0.4.

## P06. Dashboard and basic reporting

Week 8 – turn operational records into a usable overview.

- **P06.01** — Implement dashboard statistics.

- **P06.02** — Implement trip history and fuel expenditure reports.

- **P06.03** — Add charts, date filters and responsive interface improvements.

**Completion checkpoint. Dashboard and reports read actual database records. Milestone: v0.5.**

## P07. Intelligent features

Week 9 – two explainable, locally executed decision-support capabilities.

### P07A. Intelligent vehicle and driver allocation

- **P07.01** — Implement eligibility filtering and candidate scoring.

- **P07.02** — Integrate recommendations into the assignment screen and test them.

### P07B. Fuel anomaly detection

- **P07.03** — Implement historical fuel efficiency baseline and anomaly detection.

- **P07.04** — Display anomaly warnings and evaluate using controlled test data.

**Completion checkpoint. Both features work, are integrated and tested, and cannot override authorization or allocation** rules. Milestone: v0.9.

## P08. Testing, deployment and finalization

Week 10 – deliver a stable, demonstrable release.

- **P08.01** — Audit all requirements and implemented features.

- **P08.02** — Complete integration, security and business rule testing.

- **P08.03** — Fix defects, refine interface and remove unnecessary code.

- **P08.04** — Configure hosting, HTTPS, secrets and database deployment.

- **P08.05** — Verify backups, prepare demonstration data and documentation.

**Completion checkpoint. All essential features are operational, tested, documented and deployed to an appropriate** environment. Milestone: FleetIQ v1.0. A real fleet operator must validate production acceptance.

## Release milestones (master p. 2)

| Version | After | Deliverable |
|---|---|---|
| v0.1 | P02 | Working foundation and secure login |
| v0.2 | P03 | Fleet resource management |
| v0.3 | P04 | Functional trip-management MVP |
| v0.4 | P05 | Complete core operations |
| v0.5 | P06 | All core features and reporting |
| v0.9 | P07 | Intelligent release candidate |
| v1.0 | P08 | Tested, documented and deployed release |

See master pp. 9–14 for the mandatory protocol, professional standards, release gates, learning and handoff. See [AGENTS.md](../AGENTS.md) and [REQUIREMENTS.md](REQUIREMENTS.md).
