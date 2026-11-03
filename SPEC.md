# Outsource Company CRM: specification

Vocabulary is defined in `GLOSSARY.md`; decisions and their reasons are in `docs/adr/`. This file defines **what** the system does. Where it and the code disagree, fix one of them in the same change.

## 1. Scope

Internal software for staff-augmentation companies, with a client portal. There is no public sign-up: companies are created by seed data or the `create-company` command, and users join by invitation.

**Non-goals:** multiple currencies, partial payments and credit notes, business-hours SLA calendars, staff self-service, email delivery (invitation links are logged in development), payment collection.

## 2. Architecture

| Part | Technology |
|---|---|
| API | .NET 10, ASP.NET Core Minimal APIs in vertical slices (ADR 0004), EF Core 10 + PostgreSQL (Npgsql) |
| Web | React 19, TypeScript, Vite, TanStack Router and Query, React Hook Form + Zod, React Aria Components, Tailwind v4. Lists are paged and sorted by the API, so tables are plain semantic HTML with typed column definitions rather than a client-side table engine. |
| Auth | ASP.NET Core Identity with cookies and antiforgery; Authentik over OpenID Connect, optional (ADR 0003) |
| Local orchestration | .NET Aspire 13: Postgres, migration and seed worker, API on **:5080**, Vite on **:5173**, optional Authentik |
| Tests | xUnit v3; WebApplicationFactory + Testcontainers PostgreSQL; Vitest + Testing Library |
| Contract | Built-in OpenAPI document; TypeScript types generated with `openapi-typescript` and checked in CI |

Conventions:
- Every error response is RFC 9457 ProblemDetails. Input validation failures return 400 with `errors` keyed by field. A broken business rule returns 400: keyed under `errors` when one input is at fault (so a form can show it on that field, using `rateLines[0].rate` style keys for nested items), otherwise with the rule's message in `detail`. A clash with something that already exists (a taken name or email, a role still in use), including when two requests race for the same unique value, returns 409. So does an edit that loses a race with another edit of the same record. Trying to grant access you do not hold returns 403.
- A record that belongs to another company, or is outside the user's data scope, returns **404**, never 403, so its existence is not leaked. A missing permission returns **403**.
- IDs are UUID v7. Money is `numeric(18,2)` in the company's currency. Timestamps are stored in UTC, and calendar periods use the company's time zone.
- Time comes from `TimeProvider` everywhere, so tests control the clock.
- Lists of business records (clients, deals, candidates, staff, timesheets, invoices, requests) page with `?page=&pageSize=` (default 25, maximum 100) and return `{ items, page, pageSize, total }`. Bounded lists (users, roles, the permission catalogue, a client's contacts, a request's applications, renewals due) return plain arrays.
- Every endpoint is under `/api`. Portal endpoints are under `/api/portal` and accept portal users only. Session endpoints (`auth/*`, `me`, invitation acceptance) accept anyone they apply to. Every other endpoint accepts internal users only, enforced by a policy on the route group as well as by permissions.

## 3. Tenancy and access

**Company isolation (ADR 0001).** Each company-owned entity implements `ICompanyOwned`. A global query filter limits reads to the signed-in user's company. A `SaveChanges` interceptor stamps `CompanyId` on inserts. It throws if a modified or deleted entity belongs to another company, or if no company scope is set. Users are the one exception to the read filter (see ADR 0001), and are read through `CompanyUsers`.

**Permissions (ADR 0002).**

| Area | Internal permissions |
|---|---|
| Clients | `clients.view`, `clients.manage` |
| Pipeline | `pipeline.view`, `pipeline.manage` |
| Contracts | `contracts.view`, `contracts.manage`, `rates.view` |
| Recruitment | `recruitment.view`, `recruitment.manage` |
| Staff | `staff.view`, `staff.manage` |
| Timesheets | `timesheets.view`, `timesheets.manage` |
| Invoices | `invoices.view`, `invoices.manage`, `invoices.issue` |
| Requests | `requests.view`, `requests.manage` |
| Reports | `reports.operational`, `reports.financial` |
| Admin | `admin.users`, `admin.roles`, `admin.settings` |

Portal permissions: `portal.team.view`, `portal.timesheets.approve`, `portal.invoices.view`, `portal.requests.manage`, `portal.headcount.request`, `portal.users.manage`.

`rates.view` controls whether staff cost and margin figures appear in any response. Without it they are omitted, not zeroed. Contract bill rates are commercial terms and are visible to anyone with `contracts.view`, because Sales negotiates them.

**Default roles** (seeded per company; Owner is locked):

| Role | Permissions | Data scope |
|---|---|---|
| Owner | all internal | All |
| Admin | all internal except `invoices.issue` | All |
| Account Manager | clients.\*, contracts.view, staff.\*, timesheets.\*, requests.\*, recruitment.view, pipeline.view, reports.operational | Assigned |
| Sales | pipeline.\*, clients.\*, contracts.\* | All |
| Recruiter | recruitment.\*, staff.view, clients.view | All |
| Finance | clients.view, contracts.\*, rates.view, timesheets.\*, invoices.\*, reports.\* | All |
| Support Agent | requests.\*, clients.view | Assigned |
| Client Admin (portal) | all portal | own client |
| Client Manager (portal) | team, timesheets, requests, headcount | own client |
| Client Finance (portal) | invoices, team | own client |

**Data scope.** A user whose widest scope is *Assigned* sees only clients whose account team includes them, and only those clients' contracts, deals, applications, deployments, timesheets, invoices and requests. This is applied by the same central filter mechanism as company isolation.

**Delegation.** A user can grant only internal permissions they hold themselves, whether by creating or editing a role or by giving someone a role. Without this rule, `admin.roles` plus `admin.users` would amount to every permission. Only an Owner can grant, remove or deactivate an Owner. A company always keeps at least one active Owner, and Owner changes are serialized so two concurrent changes cannot remove the last two.

**Invitations.** An admin invites by email with roles (and a client, for portal users). The response returns the one-time link for the admin to pass on, because there is no email delivery. The link is also logged in development only. It is valid for 7 days and can be used once. Accepting it sets the password. A pending invitation can be reissued, which invalidates the earlier link. Email addresses are unique across all companies, because sign-in asks for an email only. Inviting an address that already has an account returns 409 with a message that does not say which company holds it.

**Demo sign-in.** When `Demo:Enabled=true`, `GET /api/auth/demo-users` lists the seeded demo accounts and `POST /api/auth/demo-sign-in {email}` signs one in. When `Demo:Enabled` is not true, both endpoints return 404.

## 4. Business rules

### Clients
- Every client has exactly one account manager, who is always on its account team.
- Client names are unique within a company, ignoring case, including clients outside the user's data scope.
- A user whose data scope is *Assigned* joins the account team of any client they create, so it stays visible to them.
- **Health** is Red if any of these hold: an SLA breach in the last 30 days; an invoice more than 30 days overdue; two or more attrition exits in the last 90 days. Otherwise it is Amber if any of these hold: one SLA breach or one attrition exit in those windows; any overdue invoice; a contract that does not auto-renew ends within 60 days with no open renewal deal. Each SLA target missed counts as a breach. Otherwise it is Green. The reasons are returned with the colour. A manual override needs a note and expires after 30 days.

### Contracts and rate lines
- A contract has a start date, an optional end date, payment terms in days, an auto-renew flag, a renewal term in months and optional SLA overrides.
- A rate line has a role title, a billing model (`PerSeatMonthly` or `Hourly`), a rate, and `EffectiveFrom`/`EffectiveTo` dates. Lines for the same role on the same contract cannot overlap. Rates are positive with at most two decimals. A line's role, billing model and rate never change once added (invoices may use them); `PATCH rate-lines/{id}` only sets or clears its last day, and a new rate is a new line. The rate card of an ended contract does not change.
- **Renewal:** when an auto-renew contract reaches its end date, the end date moves forward by the renewal term. A **renewal deal** is created 90 days before the end date of any contract without one. Contracts ending within 30, 60 or 90 days are listed as renewals due.
- A contract is *Active* between its start and end dates, *Upcoming* before its start, and *Ended* after its end, unless it renews automatically (then it stays Active until the hourly renewal job extends it). Renewals count whole terms from the day after the end date the terms set, so a contract keeps its day of the month; when a month is too short for that day, the term ends on the month's last day.
- `PATCH contracts/{id}` takes the full terms (dates, payment terms, renewal), since an end date can be cleared to make a contract open-ended.

### Pipeline
- Deal stages: `Lead → Qualified → Proposal → Negotiation → Won | Lost`. Stages may move backwards until the deal is Won or Lost. Won and Lost are final, and Lost needs a reason.
- A deal's value is monthly: seats × monthly rate. The weighted forecast uses 10, 25, 50 and 75% for the four open stages.
- Winning a **new-client** deal converts its prospect to a client. Winning a **new-client** or **expansion** deal creates a headcount request for the deal's seats and role. If no active contract has a matching rate line, the request is created as *Awaiting contract*.
- A new-client deal is for a prospect; an expansion is for an existing client, and winning one makes a former client active again. The kind is checked against the client again when the deal is won.
- A **renewal deal** is won when its contract renews: winning it by hand extends the contract by one renewal term, and an automatic renewal closes the open renewal deal as won. Its value is what the contract bills each month now: filled seats on each per-seat rate at that rate (one seat per role when no one is placed; zero for a contract billed only by the hour). The job opens at most one renewal deal per contract end date, even on several API instances.

### Recruitment
- Headcount request statuses: `AwaitingContract → Open → Filled | Cancelled`. A request references a rate line before any application can reach Offer. It becomes Filled when hires equal positions. Cancelling it withdraws every open application with reason "Request cancelled".
- Application stages: `Sourced → Screening → InternalInterview → SubmittedToClient → ClientInterview → Offer → Hired`, with `Rejected` and `Withdrawn` final and needing a reason.
  - Applications move forward only, and may skip stages, but **Offer requires client approval**, which can be given only while the application is SubmittedToClient or ClientInterview.
  - A client decline rejects the application with "Declined by client", and the same candidate cannot apply again to that request.
  - Hiring is blocked once the request is Filled.
  - A candidate can be at Offer or Hired on only one open application at a time.
  - Candidate emails are unique per company.
- **Hiring** creates a staff member (or reuses the bench staff member linked to the candidate) and a **Pending** deployment on the request's rate line, starting on the agreed start date.
- **No-show:** cancelling a Pending deployment (on or before its start date) moves its application to Withdrawn ("No-show") and reopens the position.
- An offer needs an *Open* request, so none is made on a request awaiting a contract, filled or cancelled. A hire's start date must be covered by the request's rate line and an active contract.
- A request awaiting a contract opens as soon as a matching rate line is added, or, for a rate or contract that starts later, on the day it starts (an hourly job).
- A request with a hire who has not started cannot be cancelled; cancel that deployment first.
- A client decline is recorded as such, not inferred from the reason text, so an internal rejection is never shown to the client.
- A **replacement** request links to a deployment that is ending and does not add seats.

### Deployments and bench
- Deployment statuses: `Pending → Active → Ended`, or `Pending → Cancelled`. A deployment becomes Active on its start date. Ending one requires an end date and a reason: `Resigned`, `Terminated`, `ClientEnded`, `ContractEnded` or `Redeployed`.
- A staff member has at most one Pending or Active deployment at a time. A staff member with neither is **on the bench**. Days on the bench count from the end of their last deployment, or from their hire date.
- Ending records the last day and reason; the deployment stays Active through that day and ends the day after (the hourly calendar job also activates deployments on their start date). Ending can raise a **replacement** request for one person in the same role, on the rate in effect the day after; a deployment is ended, and replaced, once. A no-show can be cancelled until the end of the start day. Someone on the bench can be placed directly on a client's current rate (`POST deployments`, with `GET contracts/current-rates?clientId=` listing the roles).
- Staff cost is returned only to holders of `rates.view` (left out of the response otherwise), and only they can set or clear it. A placement with a client outside the caller's data scope shows as "Another client" without the role.
- **Attrition** for a period: deployments ended as Resigned or Terminated, divided by average active headcount.

### Timesheets
- One timesheet covers one deployment for one Monday–Sunday week, with hours per day. Timesheets are required only for deployments on hourly rate lines.
- Hours must be between 0 and 24 for each day, and zero on any day outside the deployment's dates. More than 50 hours in a week shows a warning but is accepted.
- Statuses: `Draft → Submitted → Approved | Rejected`, and `Rejected → Draft` for editing. Only Drafts are editable. Rejection needs a comment.
- A timesheet is for a week that has started, and has no hours on days still to come. An empty week is not sent. Sending and approving check the hours against the deployment as it stands then (not cancelled, within its dates); a deployment cannot be cancelled once hours were sent, nor ended before them.
- **Deemed approval:** a timesheet still Submitted after the company's `DeemedApprovalDays` (default 7) is approved by the system and recorded as deemed approved.

### Invoicing
- The **invoice run** for a month creates or rebuilds one Draft invoice per contract that has something to bill. It never touches Issued, Paid or Void invoices. Manual lines on a draft survive rebuilds. An invoice that would total zero is not created.
- **Per-seat lines:** for each deployment active during the month, rate × (days active in the month ÷ days in the month). Start and end days are both included. A rate change mid-month splits the month into segments at each rate line's effective dates. Days after a contract that does not renew has ended are not billed, and the draft warns about them.
- **Hourly lines:** approved hours on days that are not yet invoiced, up to the end of the month. Late-approved hours from earlier months are billed on the next run, with a line labelled with their month. Each daily entry records the invoice that billed it.
- Each line is rounded to 2 decimal places, half away from zero. Tax is the company's tax rate applied to the subtotal, then rounded.
- The draft warns about unapproved hours in the month.
- **Issuing** assigns the next number for the company and year (`INV-2026-0001`) and makes the invoice immutable. The due date is the issue date plus the payment terms. *Overdue* is calculated as unpaid after the due date.
- Statuses: `Draft → Issued → Paid`, or `Issued → Void`. Voiding releases the invoice's hours and seat-months, so a re-run rebuilds them, and its number is never reused. Paid requires a payment date.

### Requests and SLAs (ADR 0006)
- Categories: `General`, `StaffIssue`, `Replacement`, `BillingQuery`, `Offboarding`. Priorities run from P1 to P4.
- Statuses: `Open → InProgress → WaitingOnClient → Resolved → Closed`.
  - Moving to WaitingOnClient requires a public reply.
  - A client reply while a request is WaitingOnClient moves it back to Open.
  - A Resolved request can be reopened within 7 days and is closed once 7 days have passed; a client reply after that finds it closed.
  - The priority can change while the request is being worked, not once it is resolved.
- Default SLA targets (first response / resolution): P1 1h/8h, P2 4h/24h, P3 8h/72h, P4 24h/120h. The client's contract in force on the day the request was raised (in the company's time zone) can override them, so a contract ending later never rewrites a request's results.
- The clock runs 24/7 from creation and pauses during WaitingOnClient. The first-response clock stops at the first public reply by an internal user, and it does not run while the request is resolved: a request resolved without a reply has its first response Met. The resolution clock stops at Resolved and resumes on reopen.
- SLA state for each target is `OnTrack`, `AtRisk` (80% or more elapsed) or `Breached` (more than 100%), or `Met` or `Missed` once stopped. A breach is recorded when it is first observed: by the hourly watch while the request is being worked, and at every status change, so a resolved request's results are final.

### Dashboards
- **Workforce** (reports.operational): people placed, starting soon and on the bench (with average days); utilisation (placed ÷ placed + bench, both company-wide, since the bench belongs to no client); attrition over 90 days against average headcount; headcount at each month end for 12 months (the current month as of today). The other figures cover the clients the caller can see.
- **Accounts** (reports.operational): every active client's health, worst first, with reasons; open requests and those at risk or breached; SLA breaches in 30 days; renewals due in 90 days.
- **Financial** (reports.financial): invoiced revenue (subtotal) per month for 12 months; outstanding and overdue totals; last month's per-seat billing, and, with `rates.view`, staff cost and gross margin.
- **Sales** (pipeline.view): weighted forecast, open deals and value, deals won and lost in 90 days, win rate.
- **Portal home**: counts for the areas the portal user can open (team, people starting soon, timesheets to approve, open requests and those waiting on them, candidates to review), and the amounts of invoices due and overdue; the rest are null.

## 5. API contract

All routes are under `/api`. Permissions are shown in brackets.

**Auth and me:** `POST auth/sign-in`, `POST auth/sign-out`, `GET auth/demo-users`, `POST auth/demo-sign-in`, `GET auth/antiforgery`, `GET me` (user, company, kind, client for portal users, permissions, data scope), `POST invitations/{token}/accept`, `GET auth/sso/authentik` (challenge).

**Admin:** `GET|POST users`, `PATCH users/{id}` (roles, active), `POST users/{id}/invitation` (reissue) [admin.users]; `GET|POST roles`, `GET|PUT|DELETE roles/{id}` [admin.roles]; `GET permissions` [admin.roles]; `GET|PUT settings` [admin.settings].

**Clients:** `GET|POST clients` (list filters: `search`, `status`), `GET|PATCH clients/{id}`, `GET clients/team-options` (people who can be put on a team), `GET clients/portal-roles`, `PUT clients/{id}/account-team`, `GET|POST clients/{id}/contacts`, `PATCH|DELETE contacts/{id}`, `POST clients/{id}/health-override`, `GET|POST clients/{id}/portal-users` [clients.view / clients.manage].

**Contracts:** `GET|POST contracts`, `GET|PATCH contracts/{id}`, `POST contracts/{id}/rate-lines`, `PATCH rate-lines/{id}`, `GET contracts/renewals-due` [contracts.view / contracts.manage].

**Pipeline:** `GET|POST deals`, `GET|PATCH deals/{id}`, `POST deals/{id}/stage`, `POST deals/{id}/win`, `POST deals/{id}/lose` [pipeline.view / pipeline.manage].

**Recruitment:** `GET|POST headcount-requests`, `GET headcount-requests/{id}`, `POST headcount-requests/{id}/cancel`, `GET|POST candidates`, `POST headcount-requests/{id}/applications`, `POST applications/{id}/stage`, `POST applications/{id}/reject`, `POST applications/{id}/withdraw`, `POST applications/{id}/hire` [recruitment.view / recruitment.manage].

**Staff:** `GET|POST staff`, `GET|PATCH staff/{id}`, `GET staff/bench`, `GET deployments`, `POST deployments/{id}/end`, `POST deployments/{id}/cancel` [staff.view / staff.manage].

**Timesheets:** `GET|POST timesheets`, `GET|PUT timesheets/{id}`, `POST timesheets/{id}/submit` [timesheets.view / timesheets.manage].

**Invoices:** `GET invoices`, `GET invoices/{id}`, `POST invoice-runs {month}`, `POST|DELETE invoices/{id}/lines` [invoices.view / invoices.manage]; `POST invoices/{id}/issue`, `POST invoices/{id}/void`, `POST invoices/{id}/payment` [invoices.issue].

**Requests:** `GET|POST requests`, `GET|PATCH requests/{id}` (priority, assignee), `POST requests/{id}/messages` (public or internal), `POST requests/{id}/status` [requests.view / requests.manage].

**Dashboards:** `GET dashboards/workforce`, `GET dashboards/accounts` [reports.operational]; `GET dashboards/financial` [reports.financial]; `GET dashboards/sales` [pipeline.view].

**Portal (`/api/portal`):** `GET team` [portal.team.view]; `GET timesheets`, `POST timesheets/{id}/approve`, `POST timesheets/{id}/reject` [portal.timesheets.approve]; `GET invoices`, `GET invoices/{id}` [portal.invoices.view]; `GET|POST requests`, `GET requests/{id}`, `POST requests/{id}/messages` [portal.requests.manage]; `GET|POST headcount-requests`, `GET candidates`, `POST applications/{id}/approve`, `POST applications/{id}/decline` [portal.headcount.request]; `GET|POST users`, `GET roles` [portal.users.manage]; `GET home`.

Portal responses never include staff cost, margin, internal notes or applications before SubmittedToClient.

## 6. Demo data

Generated by the migration worker with a fixed random seed, relative to the current date, when `Demo:Enabled=true`:
- **Harbor & Pine Outsourcing:** 8 clients, about 70 staff, 12 months of deployments, timesheets, invoices, deals and requests. Demo users: one per internal default role, plus a Client Admin and a Client Finance for the client *Brightwater Logistics*.
- **Meridian Talent Partners:** 3 clients, about 15 staff, and one Owner demo user.
- **Authentik:** one SSO user linked to the Harbor & Pine Account Manager.

## 7. Build order

The slices and their status are listed in `docs/SLICES.md`.
