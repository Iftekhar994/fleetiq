# FleetIQ V1 — Requirements

Approved design baseline: Phase 01 Revision 1.1, approved 2 December 2026. All implementation and runtime verification remain pending unless recorded in [PROGRESS.md](PROGRESS.md). Source page references refer to the retained [Phase 01 PDF](baseline/FleetIQ_V1_Phase_01_Requirements_and_Design_Baseline_Rev1.1.pdf). The original PDF controls in case of transcription or diagram ambiguity. Revision 1.0 is superseded.

Workflow, architecture and UI decisions are in [DECISIONS.md](DECISIONS.md); schema and dependency boundaries are in [ARCHITECTURE.md](ARCHITECTURE.md). All acceptance criteria are approved, not passed.

## P01.01 / SCOPE (source p. 2)

Project purpose and objectives
Problem statement. Spreadsheet, paper and phone-based coordination may create conflicting reservations, slow
approvals, uncertain availability, incomplete mileage and expense records, unsafe assignments and limited
accountability. FleetIQ centralizes these activities and provides explainable decision support.

General objective. Design, develop, test and deploy a secure, reliable, maintainable web application that
streamlines transport operations, improves allocation, records operating expenses and supports managerial
decisions.

| ID | Specific objective |
| --- | --- |
| OBJ01 | Centralize vehicle, driver and user information. |
| OBJ02 | Digitize transport requests and approvals. |
| OBJ03 | Prevent conflicting vehicle and driver assignments. |
| OBJ04 | Track vehicle availability and trip execution. |
| OBJ05 | Monitor fuel consumption, expenditure and basic maintenance. |
| OBJ06 | Provide operational dashboards and basic reports. |
| OBJ07 | Recommend suitable vehicles and drivers using intelligent allocation algorithms. |
| OBJ08 | Identify unusual fuel efficiency using historical statistical analysis. |
| OBJ09 | Ensure security, accountability and historical data integrity. |
| OBJ10 | Establish a maintainable foundation for future enterprise expansion. |

Planning assumptions
Single organization; small office, school or company; approximately 5–30 vehicles; two authenticated roles;
ten-week indicative target. These are planning assumptions, not validated customer requirements. The practicum
release and production approval are distinct milestones.
Source: Rev. 1.1 pp. 1, 10–11, 13; P01.01 approval.

## P01.01 / FUNCTIONAL REQUIREMENTS (source p. 3)

Core capabilities and intelligence

| ID / phase | Approved functional requirement |
| --- | --- |
| F01 / P02 | Authentication: secure login/logout; amended to include secure public Employee self-registration. |
| F02 / P02 | User management: Manager and Employee accounts, role management and deactivation; public Employee registrations activate immediately. |
| F03 / P03 | Vehicle management: Manager registers, edits, views and searches vehicle records. |
| F04 / P03 | Driver management: profiles, employment status and license information. |
| F05 / P03–P05 | Availability: Available, On Trip, Under Maintenance. |
| F06 / P04 | Trip requests: authenticated users submit destination, purpose, schedule, passenger count; view own history. |
| F07 / P04 | Manager reviews, approves or rejects requests. |
| F08 / P04 | Manager assigns eligible vehicle and driver; may replace either or both before departure with full validation, atomic reservation changes and audit history. |
| F09 / P04 | Start, complete and cancel trips; record departure/arrival, mileage and resource availability. |
| F10 / P05 | Fuel purchases, quantities, prices, odometer, refill information, expenditure and efficiency. |
| F11 / P05 | Basic servicing, repair cost and maintenance status; block unavailable vehicles and identify affected future reservations. |
| F12 / P06 | Manager dashboard, statistics, trip history, fuel expenditure, charts and date filters using actual records. |
| AI01 / P07.01–02 | Constraint filtering and weighted allocation recommendations using fuel efficiency and driver workload; explain results, Manager confirms, revalidate before assignment. |
| AI02 / P07.03–04 | Statistical analysis of historical valid fuel efficiency intervals; baseline, anomaly warning, explicit insufficient-data outcome; no unverified diagnosis. |

No external AI API, trained model or independent AI infrastructure. Exact weights, statistical baseline methodology and thresholds
are deferred to P07. F01/F02 amendment approved in P01.02.

## P01.01 / CONSTRAINTS (source p. 4)

Business rules and exclusions

| ID | Mandatory business rule |
| --- | --- |
| BR01 | No overlapping vehicle assignments. |
| BR02 | No overlapping driver assignments. |
| BR03 | Vehicles undergoing maintenance cannot be newly assigned or reassigned to a trip; departure is blocked until explicitly cleared. |
| BR04 | Drivers with expired licenses cannot be assigned. |
| BR05 | Passenger capacity must satisfy the trip requirement. |
| BR06 | Odometer readings must be valid and logically consistent. |
| BR07 | Fuel quantities and financial values must be validated. |
| BR08 | Completed trip history must be preserved. |
| BR09 | Employees cannot access other employees’ requests or Manager-only operations. |
| BR10 | Recommendations cannot bypass business rules or authorization. |
| BR11 | Critical changes must remain auditable. |
| BR12 | Concurrent operations must not create conflicting assignments or inconsistent records. |

Explicitly outside V1
Real-time GPS/live maps; driver portal; advanced driver analytics; maintenance cost forecasting and predictive
maintenance; advanced expenses and trip profitability; automatic document/insurance reminders; SMS/email
notifications; advanced reports; OCR receipts; native mobile apps; multi-company support; conversational AI;
payment gateways/full accounting; branch management; SaaS subscription/billing. Future possibilities are not
commitments.
Source: Rev. 1.1 pp. 1, 6, 11, 13; approved P01.01 baseline.

## P01.01 / QUALITY (source p. 5)

Non-functional requirements and stack

| ID | Requirement |
| --- | --- |
| NFR01 | Security: secure authentication, passwords, sessions, authorization and secrets. |
| NFR02 | Data integrity: constraints, transactions, concurrency and historical records. |
| NFR03 | Maintainability: Clean Architecture, explicit boundaries, readable code. |
| NFR04 | Scalability: extensible modular monolith without premature enterprise features. |
| NFR05 | Usability: responsive, accessible forms, navigation and useful messages. |
| NFR06 | Reliability: consistent validation, error handling and safe failure. |
| NFR07 | Auditability: actor, time, action and record for critical changes. |
| NFR08 | Testability: xUnit unit tests and PostgreSQL integration tests. |
| NFR09 | Recoverability: backups and verified restoration. |
| NFR10 | Deployability: environment-specific settings, HTTPS, health checks and monitoring. |
| NFR11 | Explainability: understandable recommendations and anomaly warnings. |
| NFR12 | Documentation: requirements, architecture, setup, decisions, tests and progress. |

Approved technology stack
C#, .NET 10 LTS, ASP.NET Core MVC, Razor, HTML, CSS, JavaScript, Bootstrap, PostgreSQL, pgAdmin, Entity
Framework Core, ASP.NET Core Identity, Chart.js, native C# algorithms, xUnit, VS Code, Git, GitHub, ChatGPT
and Codex. No unnecessary Python, React, Node.js, Docker, Redis, ML.NET, Kubernetes or paid AI API.

Release criteria
All 14 capabilities verified; full trip scenario passes; security, scheduling, validation and data integrity verified;
documentation, deployment and backup restoration verified. Production acceptance additionally requires real
operator validation, operational handover and no unresolved critical/high security or integrity defects.

## P01.02 / ROLES (source p. 6)

Role and permission matrix
Manager: operational administrator. Employee: requester. Driver: managed resource without login. No separate
Super Admin, dispatcher or accountant role. Public registration grants Employee only. All Managers have equal
permissions.

| Permission | Manager | Employee |
| --- | --- | --- |
| Login / logout | Yes | Yes |
| Manage user accounts and roles | Yes | No |
| Manage vehicles | Yes | No |
| Manage drivers | Yes | No |
| View fleet availability | Yes | No |
| Submit own trip requests | Yes | Yes |
| View own trip requests | Yes | Yes |
| View all trip requests | Yes | No |
| Approve / reject requests | Yes | No |
| Assign / reassign vehicle and driver | Yes | No |
| View allocation recommendations | Yes | No |
| Start trips | Yes | No |
| Complete trips | Yes | No |
| Cancel trips | Yes | No |
| Record fuel purchases | Yes | No |
| View fuel records and anomalies | Yes | No |
| Manage maintenance records | Yes | No |
| View operational dashboard | Yes | No |
| View operational reports | Yes | No |

Public registration (UC23) is an unauthenticated entry point, not an extra role. Manager may approve own request; audit required.
Authorization is enforced on the server, including record ownership; hiding UI controls is insufficient.

## P01.02 / USE CASES (source p. 7)

Use case catalog

| ID | Use case | Actor | Req. |
| --- | --- | --- | --- |
| UC01 | Login | Both | F01 |
| UC02 | Logout | Both | F01 |
| UC03 | Manage user accounts | Manager | F02 |
| UC04 | Manage vehicles | Manager | F03 |
| UC05 | Manage drivers | Manager | F04 |
| UC06 | Monitor fleet availability | Manager | F05 |
| UC07 | Submit trip request | Both | F06 |
| UC08 | View own request history | Both | F06 |
| UC09 | Review trip requests | Manager | F07 |
| UC10 | Approve trip request | Manager | F07 |
| UC11 | Reject trip request | Manager | F07 |
| UC12 | Assign or reassign vehicle and driver | Manager | F08 |
| UC13 | Start trip | Manager | F09 |
| UC14 | Complete trip | Manager | F09 |
| UC15 | Cancel trip | Manager | F09 |
| UC16 | Record fuel purchase | Manager | F10 |
| UC17 | View fuel history and efficiency | Manager | F10 |
| UC18 | Manage maintenance | Manager | F11 |
| UC19 | View operational dashboard | Manager | F12 |
| UC20 | View operational reports | Manager | F12 |
| UC21 | Obtain intelligent allocation recommendations | Manager | AI01 |
| UC22 | Review fuel anomaly warnings | Manager | AI02 |
| UC23 | Register an Employee account | Public / prospective Employee | F01/F02 |

## P01.02 / TRIP WORKFLOW (source p. 8)

Lifecycle and execution
Requested                   Approved                  Assigned                     In Progress             Completed

Requested may instead become Rejected. Approved, Assigned or In Progress may become Cancelled through
controlled operations. Completed, Rejected and Cancelled are terminal in the normal workflow.

| State | Meaning | Next permitted state |
| --- | --- | --- |
| Requested | Awaiting decision | Approved, Rejected |
| Approved | Accepted, not assigned | Assigned, Cancelled |
| Assigned | Resources reserved; pre-departure replacement allowed | Assigned (reassign), In Progress, Cancelled |
| In Progress | Actual departure recorded | Completed, Cancelled* |
| Completed | Finished and recorded | None |
| Rejected | Declined | None |
| Cancelled | Discontinued | None |

*After departure, actual usage must be recorded before release; exact procedure P04.09.

Normal workflow
Requester enters destination, purpose, planned departure/return and passenger count. Manager records approval
or rejection. Manager selects resources; the system checks eligibility and conflicts. On start, actual departure and
starting odometer are recorded and resources revalidated. On completion, arrival and ending odometer determine
distance, and resource release and history are saved atomically.

Availability versus schedule
Available means not currently on trip or under maintenance; a future reservation can still exist. Example: a
10:00–12:00 reservation conflicts with 11:00–13:00, not 12:00–13:00 if all other checks pass. Actual departure
still requires resource availability; late trips cannot cause simultaneous active trips.

UC12 — Assign or reassign vehicle and driver
Precondition: Manager; approved unassigned request or Assigned trip not yet departed. Success: validate final
vehicle/driver pair; atomically reserve resources; state Assigned. For reassignment, retain request and Trip IDs,
record reason, actor, time and old/new resources in audit. Failure: invalid eligibility, conflict, stale state or
persistence error: reject or roll back; original assignment unchanged.

## P01.02 / SUPPORTING WORKFLOWS (source p. 9)

Accounts, fleet, fuel and maintenance
Account lifecycle

```text
                                    Employee role                                                           Manager
         Register                                          Sign in              Submit request
                                       active                                                               decision
```

Public registration collects name, email, password and confirmation; assigns Employee on server; no prior
Manager approval. Manager-created accounts and role management are supported. Deactivation revokes access
and preserves history. Protect the last active Manager. First Manager is securely provisioned during P02.04;
subsequent account management in P02.05.

Fleet resources
Manager registers and updates vehicle and driver details and operational/employment status. Validate
registration/license uniqueness, capacity, mileage and license dates. Keep historical relationships. Drivers are not
login users.

Fuel

```text
          Record                                          Calculate              Refill interval             AI02
                                      Validate
         purchase                                           cost                  efficiency                analysis
```

Record vehicle, purchase date/time, quantity, price, odometer and full-tank indicator. Cost = litres × price. Use
valid refill intervals, not individual purchases as consumption. Example: 40 litres × BDT 105 = BDT 4,200.

Maintenance

```text
          Record                      Under              Block new                 Complete                Revalidate
          service                   maintenance         assignments                 service                 eligibility
```

Do not silently invalidate existing reservations. No maintenance start during an active trip. Ongoing maintenance
blocks trip departure. Identify affected future reservations; Manager may reassign before departure, wait or
cancel. Service completion releases the restriction only when other constraints permit.

Intelligence
AI01: filter eligibility, score and explain, Manager confirms, recheck and save. AI02: retrieve historical records,
calculate valid intervals, derive baseline, flag deviations or insufficient data. Both are decision support; manual
assignment works first.

## P01.04 / WIREFRAMES 1 (source p. 21)

Visual system and authentication
Light theme, dark navy navigation #14243C, blue primary #2563EB, background #F1F5F9, white surface
#FFFFFF. Readable system sans-serif; Bootstrap; consistent labels, tables, search, filters and status text. Green
available, blue on trip, amber maintenance, red rejected; colour never the only signal.

### WF01 | Login

```text
    FleetIQ / Login

    Welcome back

      Email address

      Password [show / hide]

      Sign In

    Create an Account
```

Login and logout use secure Identity. Create an Account is public; no Manager role on public forms.

### WF02 | Employee registration

```text
    FleetIQ / Employee registration

      Full name

      Email address

      Password

      Confirm password

      Create Account | Sign In
```

Auto-assign active Employee; no approval or email-verification prerequisite. Validate duplicate email, password and abuse controls.

## P01.04 / WIREFRAMES 2 (source p. 22)

Manager and Employee home
Manager navigation: Dashboard, Vehicles, Drivers, Trip Requests, Trips, Fuel, Maintenance, Reports, Users,
Logout. Employee navigation: Home, New Request, My Requests, Logout. Manager own-request access must be
available within Trip Requests.

### WF03 | Operations dashboard

```text
    FleetIQ / Operations dashboard

    Vehicles 10     Available 7     Active trips 2

    Pending 4      Maintenance 1      Fuel cost BDT 42,500

      Monthly fuel expenditure — Jan / Feb / Mar / Apr / May / Jun

    Recent trips

    Uttara: Completed | Gazipur: In Progress | Mirpur: Requested
```

Synthetic values; actual dashboard derives statistics from records. Manager only; charts and empty states included.

### WF04 | My transport requests

```text
    FleetIQ / My transport requests

    Need transportation?

      + New Trip Request

    Pending 2      Approved / Active 1      Completed 5

    Uttara — Office meeting — Requested

    Gazipur — Site visit — Assigned | Mirpur — Completed
```

Employee sees only own requests and associated progress. Personal overview is not a fleet dashboard.

## P01.04 / WIREFRAMES 3 (source p. 23)

Trip request and review
WF05 | New trip request

```text
    FleetIQ / New trip request

      Destination *

      Purpose of journey *

      Planned departure * | Planned return *

      Number of passengers *

      Submit Request | Cancel
```

Server identifies requester. No vehicle, driver, role or approval selector. Date interval and passenger count must be valid.

### WF06 | Manager request review

```text
    FleetIQ / Manager request review

    Request #1042 | Requested

    Requester: Employee 01 | Destination: Uttara

    Purpose: Office meeting | Passengers: 4

    Departure: 10 AM | Return: 12 PM

      Approve | Reject (reason required)
```

Approval records actor/time, does not assign resources. Manager can approve own request; full audit. Manager request list and detail
support review.

## P01.04 / WIREFRAMES 4 (source p. 24)

Assignment and execution
WF07 | Assign resources

```text
    FleetIQ / Assign resources

    Approved | Uttara | 4 passengers | 10 AM–12 PM

      Eligible vehicle: Toyota Axio

      Eligible driver: Driver 01

    Capacity / schedule / maintenance / employment / license checks

      Confirm Assignment / Reassignment
```

P04 manual assignment/reassignment; P07 adds WF15. Reassignment: show current and proposed resources; require reason and
confirmation; save atomically.

### WF08 | Trip execution

```text
    FleetIQ / Trip execution

    Trip #1042 | Assigned / In Progress / Completed

    Vehicle Toyota Axio | Driver 01 | Destination Uttara

      Assigned: actual departure | start odometer 45,000

      In Progress: arrival | end odometer 45,035

      Start / Reassign / Complete / Cancel
```

Reassign only while Assigned and not departed. Completed: 35 km; history preserved. Cancellation requires reason and actual usage
after departure; no terminal reopening.

## P01.04 / WIREFRAMES 5 (source p. 25)

Fleet resources
WF09 | Vehicles

```text
    FleetIQ / Vehicles

      + Add Vehicle

      Search vehicles | Status filter

    Vehicle / Registration          Capacity     Status

    Toyota Axio / DHK-001               4         Available

    Hiace / DHK-002 / 12 / On Trip; Noah / DHK-003 / 7 / Maintenance
```

Add/edit: registration, make, model, manufacturing year, passenger capacity, fuel type, current odometer and controlled status.
View/search/edit supported.

### WF10 | Drivers

```text
    FleetIQ / Drivers

      + Add Driver

    Driver                License           Employment

    Driver 01              Valid               Active

    Driver 02              Expired             Active

    Driver 03              Valid               Inactive
```

Add/edit: full name, phone, license number and expiry date, employment status. Expired/inactive drivers are ineligible.

## P01.04 / WIREFRAMES 6 (source p. 26)

Fuel and maintenance
WF11 | Record fuel purchase

```text
    FleetIQ / Record fuel purchase

      Vehicle | Purchase date and time

      Quantity 40 L | Unit price BDT 105

    Calculated total: BDT 4,200

      Odometer 45,035 km | Full-tank refill [checked]

      Save Fuel Record
```

Fuel module includes purchase history, expenditure, valid refill efficiency and anomaly warnings. Server validates and calculates
decimal cost.

### WF12 | Record maintenance

```text
    FleetIQ / Record maintenance

      Vehicle | Service date

      Service description

      Cost BDT 5,000

      Status: In Progress / Completed

      Save Maintenance Record
```

Active maintenance blocks new assignments and departure. Show affected future trips; resolve by reassignment, waiting or
cancellation. No planned end date; explicitly complete service.

## P01.04 / WIREFRAMES 7 (source p. 27)

User management and reporting
WF13 | User management

```text
    FleetIQ / User management

      + Create User

    Name              Role          Status

    Manager 01 / Manager / Active; Manager 02 / Manager / Active

    Employee 01 / Employee / Active; Employee 02 / Employee / Inactive

      Edit: Employee / Manager | Save Changes / Deactivate
```

Manager-controlled role changes and deactivation; warning and audit. All Managers equal, last active Manager protected. No Super
Admin/recovery screen.

### WF14 | Operational reports

```text
    FleetIQ / Operational reports

    Fuel Expenditure | Trip History

      From date | To date

    Example fuel expenditure BDT 42,500

    Weekly / monthly expenditure chart

    Axio BDT 12,000; Hiace 18,500; Noah 12,000
```

Actual database records, correct totals and date filtering. Manager only. Advanced reports and profitability out of scope.

## P01.04 / WIREFRAMES 8 (source p. 28)

Intelligent decision support
WF15 | Recommended resources

```text
    FleetIQ / Recommended resources

    Trip requires 4 passenger seats

    Axio + Driver 01: 92/100 — higher efficiency, suitable workload

    Noah + Driver 02: 81/100 — eligible, lower efficiency

    Hiace + Driver 03: 65/100 — higher fuel consumption

      Confirm Selected Resources
```

Scores are illustrative; formulas and weights P07. Explain ranking, handle missing data, allow manual selection, revalidate before
assignment.

### WF16 | Fuel efficiency warning

```text
    FleetIQ / Fuel efficiency warning

    Toyota Axio / DHK-001

    Baseline 12.0 km/L | Observed 7.8 km/L

    Historical efficiency chart: 11.8, 12.3, 11.9, 12.2, 11.7, 7.8, 12.1

    Illustrative deviation: 35% below baseline

    Investigate recording errors, driving conditions or mechanical issues
```

Synthetic example, not proof of theft/fault. Explicit insufficient-data result when history is inadequate. Integrated into Fuel.

## P01.04 / ACCEPTANCE CRITERIA (source p. 30)

Identity and fleet resources
F01 — Authentication

| ID | Acceptance condition |
| --- | --- |
| AC01.01 | Valid credentials allow an active user to sign in. |
| AC01.02 | Invalid credentials and deactivated accounts cannot sign in. |
| AC01.03 | Logout terminates the current authenticated session. |
| AC01.04 | Public registration creates an active Employee account without Manager approval. |
| AC01.05 | Duplicate email addresses, invalid passwords and attempts to obtain a privileged role are safely handled. |

F02 — User management

| ID | Acceptance condition |
| --- | --- |
| AC02.01 | Managers can create accounts and manage approved roles. |
| AC02.02 | Employees cannot manage users or modify their own roles. |
| AC02.03 | Multiple Managers have equal authority. |
| AC02.04 | The last active Manager cannot be deactivated or demoted, including by concurrent operations. |
| AC02.05 | Role changes and account deactivation are audited and reflected in existing session permissions. |

F03 — Vehicle management

| ID | Acceptance condition |
| --- | --- |
| AC03.01 | Managers can register, edit, list and search vehicles. |
| AC03.02 | Duplicate normalized registration numbers are rejected. |
| AC03.03 | Invalid capacity, year and odometer values are rejected. |
| AC03.04 | Unauthorized users cannot modify vehicle records. |

F04 — Driver management

| ID | Acceptance condition |
| --- | --- |
| AC04.01 | Managers can register, view and update driver profiles. |
| AC04.02 | Duplicate license numbers are rejected. |
| AC04.03 | License validity is evaluated against the planned trip period. |
| AC04.04 | Inactive or unlicensed-for-the-period drivers cannot be assigned. |

Status of all criteria on this page: approved design; implementation and runtime verification pending.

## P01.04 / ACCEPTANCE CRITERIA (source p. 31)

Availability, requests and assignment
F05 — Availability

| ID | Acceptance condition |
| --- | --- |
| AC05.01 | Vehicle status correctly reflects current operations. |
| AC05.02 | Future bookings are distinguished from current operational status. |
| AC05.03 | Vehicles undergoing maintenance cannot be assigned or started on trips. |
| AC05.04 | Resources are released correctly following trip or maintenance completion, subject to other restrictions. |

F06 — Trip requests

| ID | Acceptance condition |
| --- | --- |
| AC06.01 | Active Employees and Managers can submit valid trip requests. |
| AC06.02 | Return time must follow departure time; passenger count must be positive. |
| AC06.03 | Requests are associated with the authenticated requester on the server. |
| AC06.04 | Users can view their own request history; Employees cannot access another user's requests. |

F07 — Trip approvals

| ID | Acceptance condition |
| --- | --- |
| AC07.01 | Only Managers can approve or reject requests. |
| AC07.02 | Approval records the decision actor and timestamp. |
| AC07.03 | Rejection requires a reason and preserves request history. |
| AC07.04 | Duplicate or invalid lifecycle decisions are rejected. |

F08 — Resource assignment

| ID | Acceptance condition |
| --- | --- |
| AC08.01 | Overlapping vehicle assignments are rejected. |
| AC08.02 | Overlapping driver assignments are rejected. |
| AC08.03 | Capacity, license, employment and maintenance constraints are enforced. |
| AC08.04 | Concurrent conflicting assignment attempts cannot both succeed. |
| AC08.05 | Non-overlapping adjacent reservations are permitted when other constraints pass. |
| AC08.06 | Assignment saves atomically and produces at most one Trip per request. |

Status of all criteria on this page: approved design; implementation and runtime verification pending.
Additional reassignment acceptance criteria AC08.07–11 and AC11.05–06 appear in the approved amendment.

## P01.04 / ACCEPTANCE CRITERIA (source p. 32)

Execution, fuel, maintenance and reporting
F09 — Trip execution

| ID | Acceptance condition |
| --- | --- |
| AC09.01 | Only eligible assigned trips can start, with actual departure and starting odometer recorded. |
| AC09.02 | A resource cannot participate in two simultaneous active trips, including delayed trips. |
| AC09.03 | Invalid arrival times or ending odometer readings are rejected. |
| AC09.04 | Completion calculates distance, releases resources and preserves history atomically. |
| AC09.05 | Cancellation requires a reason; after departure actual usage must be recorded. |
| AC09.06 | Invalid lifecycle transitions and reopening terminal trips are rejected. |

F10 — Fuel management

| ID | Acceptance condition |
| --- | --- |
| AC10.01 | Managers can record valid fuel purchases and view history. |
| AC10.02 | Negative or zero quantities and invalid prices or odometer values are rejected. |
| AC10.03 | Total cost is calculated correctly on the server using decimal arithmetic. |
| AC10.04 | Efficiency calculations use suitable refill intervals rather than assuming each purchase represents consumption. |

F11 — Basic maintenance

| ID | Acceptance condition |
| --- | --- |
| AC11.01 | Managers can record service description, date, cost and status. |
| AC11.02 | Active maintenance blocks new assignments and trip starts. |
| AC11.03 | Maintenance cannot begin while a vehicle has an active trip; conflicting reservations require explicit resolution. |
| AC11.04 | Completing maintenance restores eligibility when other restrictions permit. |

F12 — Dashboard and reporting

| ID | Acceptance condition |
| --- | --- |
| AC12.01 | Dashboard statistics accurately reflect database records. |
| AC12.02 | Fuel expenditure totals agree with the underlying records. |
| AC12.03 | Date filters correctly restrict report results. |
| AC12.04 | Reports, charts and empty states display correctly; Employees cannot access operational reports. |

Status of all criteria on this page: approved design; implementation and runtime verification pending.

## P01.04 / ACCEPTANCE CRITERIA (source p. 33)

Intelligent features
AI01 — Intelligent allocation

| ID | Acceptance condition |
| --- | --- |
| AC13.01 | Ineligible vehicles and drivers are excluded before scoring. |
| AC13.02 | Eligible candidates are ranked deterministically using approved scoring rules. |
| AC13.03 | Recommendations include understandable explanations and handle missing data. |
| AC13.04 | Manager confirmation and final eligibility checks remain mandatory. |
| AC13.05 | Manual assignment continues to work independently. |

AI02 — Fuel anomaly detection

| ID | Acceptance condition |
| --- | --- |
| AC14.01 | Valid historical efficiency data produces a statistical baseline. |
| AC14.02 | Controlled test data produces expected normal and anomalous results. |
| AC14.03 | Insufficient data produces an explicit insufficient-data result. |
| AC14.04 | Warnings explain observed deviations without claiming an unverified cause. |

Status of all criteria on this page: approved design; implementation and runtime verification pending.

Given–When–Then example (AC08.01)
Given a vehicle is assigned 10:00–12:00; when a Manager attempts an 11:00–13:00 assignment; then reject it,
explain the conflict and preserve the original assignment.

## P01.04 / QUALITY ACCEPTANCE (source p. 34)

Non-functional acceptance criteria

| ID | Acceptance condition |
| --- | --- |
| NFA01 | Authentication: passwords securely hashed; login and registration abuse controls verified. |
| NFA02 | Authorization: direct requests to restricted endpoints and unauthorized records denied. |
| NFA03 | Architecture: project dependency direction matches approved design. |
| NFA04 | Database integrity: PostgreSQL constraints, foreign keys and reviewed migrations verified. |
| NFA05 | Concurrency: simultaneous conflicting operations cannot corrupt records. |
| NFA06 | Transaction integrity: simulated failures roll back incomplete changes. |
| NFA07 | Responsive design: essential screens usable at 360, 768 and 1440 px. |
| NFA08 | Accessibility: forms labelled, keyboard-accessible and readable; useful validation messages. |
| NFA09 | Auditability: critical changes retain actor, timestamp, action and record information. |
| NFA10 | Logging: useful diagnostics without credentials or secrets. |
| NFA11 | Persistence: records remain after application and database restarts. |
| NFA12 | Recovery: backups restored successfully; authorized Manager recovery procedure documented and verified. |
| NFA13 | Deployment: HTTPS, secrets, health checks and environment configuration verified. |
| NFA14 | Testing: relevant xUnit unit tests, PostgreSQL integration tests and manual checks pass. |
| NFA15 | Documentation: repository records accurately reflect implementation. |
| NFA16 | Release security: no unresolved critical/high security or data-integrity defects. |

All 16 criteria approved, not yet executed. Real fleet operator validation and production readiness are separate from practicum
design approval.

## P01.04 / END-TO-END (source p. 35)

Demonstration and release verification

| Step | Expected result |
| --- | --- |
| 1 | Initial Manager securely provisioned. |
| 2 | Manager registers vehicle and eligible driver. |
| 3 | Employee self-registers and logs in immediately. |
| 4 | Employee requests transport for four passengers. |
| 5 | Manager reviews and approves. |
| 6 | System recommends eligible candidates (after P07). |
| 7 | Manager confirms; conflict checks pass. |
| 8 | Trip starts with 45,000 km departure odometer. |
| 9 | Trip completes at 45,035 km; distance 35 km; resources released. |
| 10 | 40 L × BDT 105 fuel purchase = BDT 4,200. |
| 11 | Service recorded; maintenance availability restrictions verified. |
| 12 | Dashboard and analysis reflect valid database records. |

Mandatory negative and recovery scenarios (Rev. 1.1 p. 9)
Employee accessing manager page denied; overlapping vehicle and driver assignment rejected; maintenance
vehicle and expired license blocked; invalid ending mileage and negative fuel quantity rejected; completed trip
history preserved and resources released; insufficient fuel history yields no unreliable prediction; saved records
survive database restart.

Release gates
Functional: all 12 core and 2 intelligent features and end-to-end scenario. Security: no critical/high unresolved
security/integrity issues; concurrency and validation evidence. Operations: hosting, HTTPS, secrets, monitoring,
migrations, backup/restore and rollback. Pilot/support: real operator validates, users trained, support owner and
issue procedure agreed. If pilot/hosting evidence missing, label release candidate.
Synthetic expected results only. AI02 requires separate controlled historical refill data, not one purchase.

## ADDENDUM / ACCEPTANCE CRITERIA (source p. 38)

Reassignment and maintenance tests
Seven additional functional acceptance criteria extend the original 63 without renumbering. All are approved in
scope by the reassignment amendment; implementation and testing are pending.

| ID | Acceptance condition |
| --- | --- |
| AC08.07 | An authorized Manager can replace the vehicle, driver or both on an Assigned trip before departure; same Trip and request IDs, schedule and approval remain; only replaced reservations are released. |
| AC08.08 | Employee, unauthenticated user, unassigned request, started trip or terminal trip cannot perform reassignment; no data changes occur. |
| AC08.09 | Invalid capacity, maintenance, license, inactive driver or conflicting replacement is rejected; the original assignment and reservations remain intact. A retained resource does not conflict with its own trip. |
| AC08.10 | Concurrent reassignment, assignment, start, cancellation or maintenance changes cannot cause double booking, stale state updates or partial reservation changes. Simulated failure rolls back all related changes, including audit. |
| AC08.11 | Successful reassignment requires a reason and writes an atomic audit event with actor, time, Trip ID and old/new vehicle and driver IDs; earlier history remains available. |
| AC11.05 | Starting maintenance with unknown end date identifies affected future reservations and warns the Manager; no automatic cancellation or replacement occurs. Manager can explicitly reassign, wait or cancel. |
| AC11.06 | When a booked departure arrives during ongoing maintenance, start is rejected; elapsed time does not clear maintenance. Explicit completion permits departure only after all eligibility and conflict checks pass. |

Regression evidence
Use PostgreSQL integration tests with competing operations and rollback cases; verify the Manager-only Reassign
action, reason and confirmation in WF07/08 and affected-reservation warning in WF12. Re-run AC05.03,
AC08.01–06, AC09.01–06, AC11.01–04 and NFA02/04–06/09. No runtime evidence exists yet.
Revision 1.1 supersedes the prior open proposal. P01 remains approved; no new development subphase, module, role or
dependency is added.
