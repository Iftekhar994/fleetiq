# FleetIQ V1 — Decisions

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
