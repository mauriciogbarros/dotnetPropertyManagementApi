# Progress Tracker

**Tracks:** [Plan.md](Plan.md) · **Last updated:** 2026-12-30 (after `9571572`)

**Now:** M1 Week 2, persistence: EF Core mappings with table-per-type.

## Overview

**Overall: 9%** `█░░░░░░░░░░░` (1.5 of 18 planned weeks; each week counts by the share of its items done)

| Milestone | Weeks | Status | Progress | Items |
|---|---|---|---|---|
| [M0: Foundations](#m0-foundations-week-1) | 1 | ✅ Done | `██████████` 100% | 9 / 9 |
| [M1: Identity and accounts](#m1-identity-and-accounts-weeks-2-to-4) | 2–4 | 🟡 In progress | `███░░░░░░░` 35% | 14 / 39 |
| [M2: Building structure](#m2-building-structure-weeks-5-and-6) | 5–6 | ⬜ Not started | `░░░░░░░░░░` 0% | 0 / 9 |
| [M3: Leasing](#m3-leasing-weeks-7-and-8) | 7–8 | ⬜ Not started | `░░░░░░░░░░` 0% | 0 / 13 |
| [M4: Maintenance tickets](#m4-maintenance-tickets-weeks-9-to-13) | 9–13 | ⬜ Not started | `░░░░░░░░░░` 0% | 0 / 18 |
| [M5: Financial milestone](#m5-financial-milestone-weeks-14-to-16) | 14–16 | ⬜ Not started | `░░░░░░░░░░` 0% | 0 / 10 |
| [M6: Hardening and release](#m6-hardening-and-release-weeks-17-and-18) | 17–18 | ⬜ Not started | `░░░░░░░░░░` 0% | 0 / 10 |

## Timeline: planned vs actual

The plan has no calendar dates, so planned Week 1 is placed on the week M0 work began (2026-11-16), one plan week per calendar week. The actual M1 bar runs to the last update.

```mermaid
gantt
  title Planned vs actual
  dateFormat YYYY-MM-DD
  axisFormat %b %d
  section Planned
  M0 Foundations            :p0, 2026-11-16, 7d
  M1 Identity and accounts  :p1, after p0, 21d
  M2 Building structure     :p2, after p1, 14d
  M3 Leasing                :p3, after p2, 14d
  M4 Maintenance tickets    :p4, after p3, 35d
  M5 Financial              :p5, after p4, 21d
  M6 Hardening and release  :p6, after p5, 14d
  section Actual
  M0 Foundations            :done, a0, 2026-11-17, 2026-11-27
  M1 Identity and accounts  :active, a1, 2026-12-01, 2026-12-30
```

## Automated tests

Unit and architecture test cases (each `[InlineData]` row counts as one), at the last commit of each day they changed.

```mermaid
xychart-beta
  title "Test cases"
  x-axis ["Nov 27", "Dec 1", "Dec 3", "Dec 4", "Dec 5", "Dec 7", "Dec 9", "Dec 10", "Dec 12", "Dec 17", "Dec 27", "Dec 30"]
  y-axis "Tests" 0 --> 200
  line [4, 34, 57, 77, 81, 84, 128, 150, 164, 180, 185, 209]
```

| Date | Commit | Tests | What was added |
|---|---|---|---|
| 2026-11-27 | `26613d8` | 4 | Layer dependency tests |
| 2026-12-01 | `3e314cd` | 34 | `Entity`, `User` |
| 2026-12-03 | `2531e74` | 57 | `UserCredential` and its lockout policy |
| 2026-12-04 | `b5cff59` | 77 | `EmergencyContact`, `Tenant` |
| 2026-12-05 | `a6f8ffa` | 81 | `Admin` |
| 2026-12-07 | `05dcfa3` | 84 | `today` passed into `User` |
| 2026-12-09 | `3d6114e` | 128 | `Employee` lifecycle, `Manager`, `Guard` |
| 2026-12-10 | `2c68022` | 150 | `Technician`, `Wage` |
| 2026-12-12 | `c3e4c20` | 164 | Wage history in `Employee` |
| 2026-12-17 | `27d9d93` | 180 | `ChangeWage` |
| 2026-12-27 | `d99a53c` | 185 | Termination checks against scheduled wages |
| 2026-12-30 | `9571572` | 209 | `CancelScheduledWage`, `Note` and `EmployeeNote` |

## Decisions

| ADR | Decision | Recorded | Updates |
|---|---|---|---|
| [0001](adr/0001-clean-architecture-with-enforced-layers.md) | Clean architecture with enforced layers | 2026-11-27 | |
| [0002](adr/0002-user-credentials-in-domain.md) | User credentials in the domain | 2026-12-03 | |
| [0003](adr/0003-owned-value-object-histories.md) | Wage and rate histories as owned value objects | 2026-12-07 | 2026-12-08, 2026-12-10 (×2), 2026-12-11, 2026-12-30 |
| [0004](adr/0004-abstract-note-with-typed-subjects.md) | An abstract note with typed subjects | 2026-12-30 | |

Smaller decisions are in [Design.md section 8](Design.md).

---

## Milestones

Legend: ✅ done · 🟡 in progress · ⬜ not started. A commit hash marks where an item was finished.

### M0: Foundations (Week 1)

✅ Done 2026-11-27.

- [x] Solution with four source projects and five test projects
- [x] `.editorconfig` and central package management
- [x] `global.json` pinning the SDK
- [x] Docker Compose with PostgreSQL, credentials from `.env` (`311fff5`)
- [x] GitHub Actions CI: restore, format check, build, test
- [x] Architecture tests for the layer dependencies (`c3ce579`)
- [x] `.env.example`
- [x] `Design.md` and `Plan.md` in `docs/`
- [x] Open decisions resolved, ADR 0001 (`7422a48`)

### M1: Identity and accounts (Weeks 2 to 4)

#### Week 2: domain and persistence 🟡 14 / 22

Domain:

- [x] `Entity` base class and `User` (`3e314cd`)
- [x] `UserCredential` with lockout policy, ADR 0002 (`1ddd59d`)
- [x] `EmergencyContact` value object (`a1b08b7`)
- [x] `Tenant` (`b5cff59`)
- [x] `Admin` (`a6f8ffa`)
- [x] `Employee` with termination and rehire (`b8d2e9c`)
- [x] `Manager` (`e05c313`)
- [x] `Technician` with the unresolved-ticket check and `IsAssignable` (`d900d22`)
- [x] `Wage` value object, ADR 0003 (`2c68022`)
- [x] Wage history in `Employee`: hire, finalise, rehire, `GetWageOn` (`c3e4c20`)
- [x] `ChangeWage` (`27d9d93`)
- [x] Termination checks against scheduled wages (`d99a53c`)
- [x] Cancel a scheduled wage (`7f17bb1`)
- [x] Abstract `Note` and `EmployeeNote`, ADR 0004 (`9571572`)

Persistence:

- [ ] EF Core mappings with table-per-type ← **now**
- [ ] Credentials table
- [ ] Case-insensitive unique email (`citext`)
- [ ] Owned wage history mapping
- [ ] Employee note table
- [ ] First migration
- [ ] Testcontainers setup
- [ ] Persistence tests

#### Week 3: login and API basics ⬜ 0 / 9

- [ ] Login use case
- [ ] Password hashing
- [ ] JWT issuance (HttpOnly cookies, 30-minute access token, 7-day rotated refresh token)
- [ ] Role claims and authorization skeleton
- [ ] FluentValidation
- [ ] Problem Details and global exception handling
- [ ] Serilog
- [ ] OpenAPI with a UI
- [ ] Seeder for the first admin account

#### Week 4: account endpoints ⬜ 0 / 8

- [ ] Create account (employees with their initial wage)
- [ ] View and edit account (name, phone, date of birth)
- [ ] Deactivate and reactivate
- [ ] Change email, with an email sender abstraction
- [ ] Audit fields through a `SaveChanges` interceptor
- [ ] API tests for the account rows of the permission matrix
- [ ] Login screen (Blazor)
- [ ] Accounts screen (Blazor)

**Done when:** the admin creates a manager, who creates a tenant and a technician, and you can log in as each.

### M2: Building structure (Weeks 5 and 6)

#### Week 5 ⬜ 0 / 5

- [ ] `Unit` aggregate (types, nullable-field rules, status)
- [ ] Rate history
- [ ] Check constraints
- [ ] Unit endpoints
- [ ] Units screen (Blazor)

#### Week 6 ⬜ 0 / 4

- [ ] Appliances
- [ ] Skills and technician skills
- [ ] Wage change endpoint, with its note
- [ ] Wage history and employee note endpoints with their permissions

**Done when:** the right roles can manage units, appliances, skills, and wages.

### M3: Leasing (Weeks 7 and 8)

#### Week 7 ⬜ 0 / 8

- [ ] Lease and occupants
- [ ] Overlap exclusion constraint
- [ ] Partial unique index on the active lease per tenant
- [ ] Lease rules: private units only, age check, no new lease while one is active
- [ ] Lease renewal by extending the end date
- [ ] `can_request_move_out` flag
- [ ] "Own lease" authorization handler
- [ ] Read-only access for former tenants

#### Week 8 ⬜ 0 / 5

- [ ] Move-out request workflow
- [ ] Move-out pre-conditions (tickets reassigned, charges settled)
- [ ] Occupant endpoints
- [ ] Unit status derived from leases
- [ ] Tenant screens (Blazor)

**Done when:** the whole tenancy lifecycle works.

### M4: Maintenance tickets (Weeks 9 to 13)

#### Week 9 ⬜ 0 / 2

- [ ] Ticket aggregate and state machine, test-first
- [ ] Ticket, comment and event persistence, with the `xmin` concurrency token

#### Week 10 ⬜ 0 / 3

- [ ] Ticket use cases (open, assign, start, work done, resolve, rework, close, cancel, comment)
- [ ] An event for every action
- [ ] Invalid transitions return 409

#### Week 11 ⬜ 0 / 9

- [ ] Category review request
- [ ] Category review dismissal
- [ ] Manager's review queue
- [ ] Role-specific response models
- [ ] Tenant visibility during the lease
- [ ] Filtering and pagination
- [ ] Unit maintenance history
- [ ] Unit decommission guard
- [ ] Technician termination guard

#### Week 12 ⬜ 0 / 3

- [ ] Matrix-driven API tests for every ticket row and role
- [ ] Concurrency conflict test
- [ ] Blazor flows for all roles

#### Week 13 ⬜ 0 / 1

- [ ] Cleanup buffer

**Done when:** the full ticket lifecycle is demonstrable in the UI for every role.

### M5: Financial milestone (Weeks 14 to 16)

#### Week 14 ⬜ 0 / 4

- [ ] Charge and Payment, unique per lease, period and type
- [ ] Manual payment recording
- [ ] Derived status (paid, partial, overdue)
- [ ] Charge voiding with a required reason

#### Week 15 ⬜ 0 / 3

- [ ] Monthly charge generation as an idempotent background service
- [ ] Tenant payment history
- [ ] Manager financial reports

#### Week 16 ⬜ 0 / 3

- [ ] Time entries
- [ ] Labor cost per ticket, unit and category
- [ ] Matching screens

**Done when:** the reports reconcile in integration tests.

### M6: Hardening and release (Weeks 17 and 18)

#### Week 17 ⬜ 0 / 5

- [ ] API Dockerfile and full-stack Compose
- [ ] Health checks and rate limiting
- [ ] Serilog correlation IDs
- [ ] Index review of the main queries
- [ ] Demo seed data for every role

#### Week 18 ⬜ 0 / 5

- [ ] README with an architecture diagram and one-command setup
- [ ] Polished OpenAPI documentation
- [ ] Final CI (build, test, format, Docker build)
- [ ] Demo screenshots
- [ ] Tagged release

**Done when:** a fresh clone plus `docker compose up` lets you log in as each role.

---

## How to update

After each committed step, in the docs commit that follows it:

1. Tick the item and add its commit hash; move the **now** marker and the "Now" line at the top.
2. Update the week, milestone and overall counts and bars. A bar has 10 blocks, one per 10% (rounded down); the overall bar has 12.
3. If the test count changed, add a row to the tests table and a point to the chart.
4. Extend the actual bar in the timeline to the update date; when a milestone ends, mark it `done` and start the next one as `active`.
5. Record a new ADR or ADR update in the decisions table.

When the plan changes, change Plan.md first, then mirror it here.
