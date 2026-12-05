# FleetIQ V1 — Architecture

Approved design baseline: Phase 01 Revision 1.1, approved 2 December 2026. All implementation and runtime verification remain pending unless recorded in [PROGRESS.md](PROGRESS.md). Source page references refer to the retained [Phase 01 PDF](baseline/FleetIQ_V1_Phase_01_Requirements_and_Design_Baseline_Rev1.1.pdf). The original PDF controls in case of transcription or diagram ambiguity. Revision 1.0 is superseded.

Approved direct production references: Domain → none; Application → Domain; Infrastructure → Application and Domain; Web → Application and Infrastructure. The diagram below expresses compile-time references, not runtime calls.

```mermaid
flowchart TD
    Web --> Application
    Web --> Infrastructure
    Infrastructure --> Application
    Infrastructure --> Domain
    Application --> Domain
```

See [DECISIONS.md](DECISIONS.md) for AD01–AD16 and the amendment. The database dictionary is logical design only; migrations and constraints are not implemented.

## P01.03 / DATABASE (source p. 11)

Logical entity relationship diagram
Seven primary entities plus AuditLog and supporting ASP.NET Core Identity tables. The diagram summarizes main
relationships; the dictionary specifies individual actor foreign keys.

```text
                                                              ApplicationUser              1

                                                                  Identity accounts

                                                                            1

                                                                            0..*                                          0..*

               Identity tables                                     TripRequest                                     AuditLog
             Roles / claims / tokens                              Request + decision                          Actor / action / record

                                                                            1

                                                                            0..1

             Vehicle                1              0..*                 Trip             0..*                 1             Driver
          Fleet resource                                     Assignment + execution                                      Fleet resource

                  1

                                    FuelRecord
                                                                                       MaintenanceRecord
                                    0..* per vehicle
                                                                                           0..* per vehicle
```

| Parent | Child / relationship |
| --- | --- |
| ApplicationUser | TripRequest (requester, decision and cancellation actors): one-to-many |
| ApplicationUser | Trip (assignment and execution actors): one-to-many |
| TripRequest | Trip: one-to-zero-or-one; unique TripRequestId |
| Vehicle / Driver | Trip: one-to-many each |
| Vehicle | FuelRecord and MaintenanceRecord: one-to-many each |
| ApplicationUser | FuelRecord, MaintenanceRecord, AuditLog: recording/actor relationships; system audit actor may be null |

PK = primary key; FK = foreign key. References preserve historical records; audit entity references are generic identifiers, not a
polymorphic database FK. Diagram intentionally summarizes actor and Identity links.

## P01.03 / DATA DICTIONARY 1 (source p. 12)

Identity and vehicles
ApplicationUser | P02.03–05

| Field | Logical type | Rule |
| --- | --- | --- |
| Id | UUID | PK; ASP.NET Core Identity key |
| FullName | String (150) | Required |
| Email | String (256) | Required; unique normalized email |
| PasswordHash | Identity-managed | Never plaintext |
| IsActive | Boolean | Enabled or disabled |
| CreatedAt | Timestamp | Creation time |
| DeactivatedAt | Timestamp? | Optional deactivation time |
| Identity fields | Framework-managed | Security stamps, lockout, etc. |
| Role | Identity relationship | Manager or Employee; not duplicated as a custom column |

Vehicle | P03.01–03

| Field | Logical type | Rule |
| --- | --- | --- |
| Id | UUID | PK |
| RegistrationNumber | String (30) | Required; unique normalized value |
| Make | String (80) | Manufacturer |
| Model | String (80) | Model |
| ManufacturingYear | Integer | Valid year |
| PassengerCapacity | Integer | Positive; excludes driver |
| FuelType | Enum | Controlled supported types |
| CurrentOdometer | Decimal (12,2) | Non-negative km |
| Status | Enum | Available / OnTrip / UnderMaintenance |
| CreatedAt | Timestamp | Creation time |
| UpdatedAt | Timestamp | Last modification |

Logical schema only; Identity supporting tables use framework mappings. Field lengths and precision are approved design
conventions, to be verified during implementation.

## P01.03 / DATA DICTIONARY 2 (source p. 13)

Drivers and trip requests
Driver | P03.04–05

| Field | Logical type | Rule |
| --- | --- | --- |
| Id | UUID | PK |
| FullName | String (150) | Required |
| PhoneNumber | String (30) | Required contact information |
| LicenseNumber | String (50) | Required; unique normalized value |
| LicenseExpiryDate | Date | License validity |
| EmploymentStatus | Enum | Active / Inactive |
| CreatedAt | Timestamp | Creation time |
| UpdatedAt | Timestamp | Last modification |

TripRequest | P04.01–03

| Field | Logical type | Rule |
| --- | --- | --- |
| Id | UUID | PK |
| RequestedByUserId | UUID | FK to ApplicationUser |
| Destination | String (250) | Required |
| Purpose | String (1000) | Required |
| PlannedDepartureAt | Timestamp | Scheduled departure |
| PlannedReturnAt | Timestamp | After departure |
| PassengerCount | Integer | Positive |
| Status | Enum | Requested / Approved / Rejected / Cancelled |
| RequestedAt | Timestamp | Submission time |
| DecidedByUserId | UUID? | FK to ApplicationUser |
| DecidedAt | Timestamp? | Approval/rejection time |
| RejectionReason | String? (500) | Required if rejected |
| CancelledByUserId | UUID? | Pre-assignment cancellation actor |
| CancelledAt | Timestamp? | Pre-assignment cancellation time |
| CancellationReason | String? (500) | Required if cancelled |

## P01.03 / DATA DICTIONARY 3 (source p. 14)

Trip assignments and execution
Trip | P04.04–10

| Field | Logical type | Rule |
| --- | --- | --- |
| Id | UUID | PK |
| TripRequestId | UUID | Unique FK to TripRequest |
| VehicleId | UUID | FK to Vehicle |
| DriverId | UUID | FK to Driver |
| AssignedByUserId | UUID | FK to ApplicationUser |
| AssignedAt | Timestamp | Assignment time |
| ScheduledStartAt | Timestamp | Copied from approved request |
| ScheduledEndAt | Timestamp | Copied from approved request |
| Status | Enum | Assigned / InProgress / Completed / Cancelled |
| ActualDepartureAt | Timestamp? | Recorded when started |
| ActualArrivalAt | Timestamp? | Recorded when ended after departure |
| StartOdometer | Decimal? (12,2) | Starting mileage |
| EndOdometer | Decimal? (12,2) | At least starting mileage |
| StartedByUserId | UUID? | Manager starting trip |
| CompletedByUserId | UUID? | Manager completing trip |
| CancelledByUserId | UUID? | Manager cancelling trip |
| CancelledAt | Timestamp? | Cancellation time |
| CancellationReason | String? (500) | Required when cancelled |

Separate request and execution status

| TripRequest | Trip | Displayed |
| --- | --- | --- |
| Requested | None | Requested |
| Rejected | None | Rejected |
| Approved | None | Approved |
| Cancelled | None | Cancelled |
| Approved | Assigned | Assigned |
| Approved | InProgress | In Progress |
| Approved | Completed | Completed |
| Approved | Cancelled | Cancelled |

One Trip per request. Request retains original decision. AD15: Assigned trips may be reassigned before departure; cancelled trips
stay terminal and require a new request. See approved amendment.

## P01.03 / DATA DICTIONARY 4 (source p. 15)

Fuel, maintenance and audit
FuelRecord | P05.01–02

| Field | Logical type | Rule |
| --- | --- | --- |
| Id | UUID | PK |
| VehicleId | UUID | FK to Vehicle |
| PurchasedAt | Timestamp | Purchase date/time |
| QuantityLitres | Decimal (12,3) | Positive |
| PricePerLitre | Decimal (12,2) | Positive |
| TotalCost | Decimal (14,2) | Server-calculated |
| Odometer | Decimal (12,2) | Non-negative km |
| IsFullTank | Boolean | Full refill indicator |
| RecordedByUserId | UUID | FK to ApplicationUser |
| CreatedAt | Timestamp | Recording time |

MaintenanceRecord | P05.03–04

| Field | Logical type | Rule |
| --- | --- | --- |
| Id | UUID | PK |
| VehicleId | UUID | FK to Vehicle |
| ServiceDate | Date | Maintenance date |
| Description | String (1000) | Service description |
| Cost | Decimal (14,2) | Non-negative |
| Status | Enum | InProgress / Completed |
| CompletedAt | Timestamp? | Required if completed |
| RecordedByUserId | UUID | FK to ApplicationUser |
| CreatedAt | Timestamp | Recording time |
| UpdatedAt | Timestamp | Last modification |

## P01.03 / DATA DICTIONARY 5 (source p. 16)

Audit, data conventions and calculations
AuditLog | P02.06 onward

```text
 Audit, data conventions and calculations
 AuditLog | P02.06 onward
   Field                                   Logical type               Rule

   Id                                      UUID                       PK

   ActorUserId                             UUID?                      FK to ApplicationUser; null for system actions

   Action                                  String (100)               Action performed

   EntityType                              String (100)               Affected entity type

   EntityId                                UUID?                      Affected record identifier

   OccurredAt                              Timestamp                  Event time

   Details                                 JSON                       Sanitized changes; reassignment records old/new resource
                                                                      IDs and reason
```

| C# logical type | PostgreSQL type / convention |
| --- | --- |
| Guid | uuid (all primary keys including Identity) |
| string | varchar / text |
| int | integer |
| decimal | numeric (money, fuel, mileage) |
| bool | boolean |
| DateOnly | date (license expiry/service) |
| DateTime UTC | timestamptz (display configured organization time zone) |
| Enum | Integer with constraints |
| Nullable (?) | Optional value |

Measurement and derived values
Kilometres, litres, km/L; initial BDT currency configurable for deployment, no multi-currency or conversion.
Decimal arithmetic for money. Derive trip distance from ending minus starting odometer; store server-computed
fuel cost; calculate valid refill efficiency, dashboard totals, driver workload, allocation scores and anomaly
warnings from operational records. No dedicated dashboard or model tables.

## P01.03 / INTEGRITY (source p. 17)

Database and concurrency safeguards

| Rule | Enforcement design |
| --- | --- |
| Duplicate registration, license or email | Unique normalized database constraints |
| Negative fuel quantity; invalid capacity or time interval | Database checks and application validation |
| One Trip per request | Unique TripRequestId foreign key |
| Missing related records | Foreign key constraints |
| Overlapping scheduled vehicle or driver assignments | PostgreSQL range exclusion constraints plus transaction checks |
| Expired license / inactive driver / maintenance | Transactional business validation |
| History | Restrict destructive deletion; no cascading operational history deletion |
| Unauthorized record access | Server-side role and record-level authorization |

Assignment and actual departure
Proposed and approved design: range-based exclusion constraints using PostgreSQL btree_gist; lock relevant
records in a consistent order, recheck eligibility and save atomically. Reassignment uses the same locks and
constraints; update the existing Trip and audit atomically, retaining the original on failure. Adjacent intervals
allowed. Active-trip uniqueness prevents simultaneous actual trips even with late return. P04.05 must verify
extension availability, locking, constraint and concurrent integration tests.

Vehicle state

```text
                  Available                                    On Trip                                      Available

                                                              Under
                  Available                                                                                 Available
                                                            Maintenance
```

Trip starts/ends and related resource status changes are atomic. Maintenance cannot begin during an active trip;
conflicts with future reservations must be explicitly resolved. Basic maintenance status starts in P03; full servicing
records in P05. Historical corrections must be validated and audited; specific procedures deferred.
Design only: no migration, PostgreSQL constraint or transaction has been run. Exact delayed-trip, odometer correction and
post-departure cancellation cases remain for implementation.

## P01.03 / ARCHITECTURE (source p. 18)

Clean Architecture and modular monolith
One deployable ASP.NET Core MVC application, one PostgreSQL database. Modules: Identity, Vehicles, Drivers,
Trips, Fuel, Maintenance, Reporting, Intelligence and Audit. Organize by feature within four production projects,
not by separate deployable services.

```text
                                                            FleetIQ.Web
                                                       MVC / Razor / composition

                     FleetIQ.Application                                                 FleetIQ.Infrastructure
                 Use cases / contracts / algorithms                                     EF Core / Identity / persistence

                                                          FleetIQ.Domain
                                                           Entities / invariants
```

Arrows are compile-time project references, not runtime flow.

| Project | Allowed references / responsibility |
| --- | --- |
| Domain | None. Framework-independent entities and fundamental rules. |
| Application | Domain. Use cases, contracts, workflow coordination and algorithms. |
| Infrastructure | Application, Domain. Central EF Core DbContext, migrations, PostgreSQL, Identity and persistence. |
| Web | Application, Infrastructure. MVC controllers, Razor, middleware and dependency injection; no business workflows directly against DbContext. |

Runtime example
Browser submits vehicle form → Web controller checks authorization/input → Application use case coordinates
→ Domain enforces invariants → Infrastructure implements persistence contract → PostgreSQL saves valid
record → Web returns confirmation/error. Domain does not connect to the database. ApplicationUser is an
Infrastructure Identity class; Domain references user IDs only.

## P01.03 / ARCHITECTURE (source p. 19)

Solution structure, security and testing
Workspace: D:\Development\FleetIQ

| Location | Planned contents |
| --- | --- |
| Root | FleetIQ.sln, AGENTS.md, README.md, .gitignore |
| src/ | FleetIQ.Domain/; FleetIQ.Application/; FleetIQ.Infrastructure/; FleetIQ.Web/ |
| tests/ | FleetIQ.UnitTests/; FleetIQ.IntegrationTests/ |
| docs/ | REQUIREMENTS.md; ARCHITECTURE.md; ROADMAP.md; PROGRESS.md; DECISIONS.md |

Security design
ASP.NET Core Identity hashes passwords; unique normalized email; no public role selection or activation field.
Registration plus Employee role assignment succeeds atomically. Rate limits and lockout protect public endpoints;
anti-forgery protection for forms; parameterized EF operations; record-level authorization; session revocation or
revalidation after role or active-status change; protected secrets; transactional last-active-Manager safeguard;
sanitized audit records. No email-verification prerequisite for immediate access.

Testing architecture
UnitTests: domain rules, calculations, deterministic algorithms. IntegrationTests: PostgreSQL persistence, foreign
keys, constraints, transactions, authorization and concurrent workflows. Test actual database behavior, not only
mocks. Examples: invalid capacity, expired license, role escalation, conflicting assignments, delayed active trips,
invalid odometer, rollback and insufficient fuel data.

Future organizational ownership
All records belong to the single organization operating the installation. Do not create organization or tenant tables
now. Later multi-company support will require tenant-aware migrations, scoped queries and authorization, revised
uniqueness and isolation tests. V2+ may introduce GPS, driver portal, preventive maintenance, APIs, ERP,
branches or SaaS only after explicit scope approval. Clean Architecture facilitates extension but does not itself
provide tenant isolation.
Rev. 1.1 pp. 3, 11, 13–14. Exact package versions and implementation details are deferred to P02 onward.
