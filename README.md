# Outsource Company CRM

Internal software for a staff-augmentation business: the company that places its own people with client businesses, bills them by the seat or by the hour, and answers their requests. It covers the whole loop:
- winning a client;
- signing the contract and its rate card;
- recruiting for the seats;
- placing people;
- logging their hours;
- invoicing;
- support with SLA targets.

Each client gets a portal for its own slice of the data.

It is multi-tenant: several outsourcing companies share one database, each sees only its own records, and a user whose role is limited to *assigned* clients sees only the clients on their account team.

## Screenshots

The operations home for an internal owner: workforce, account health, finance and sales at a glance.

![Operations dashboard, light theme](docs/screenshots/dashboard-light.png)

The same dashboard in the dark theme.

![Operations dashboard, dark theme](docs/screenshots/dashboard-dark.png)

A client's view of the same company: the portal home lists only what needs them, in the portal's own colours.

![Client portal home for Brightwater Logistics](docs/screenshots/client-portal.png)

## What it does

| Area | What you can do |
|---|---|
| **Access** | Invite users, build roles from a fixed permission catalogue, limit a role to assigned clients. Clients invite their own portal colleagues. |
| **Clients** | Clients and prospects with an account manager and team, contacts, and a health colour (Green / Amber / Red) with the reasons and a 30-day manual override. |
| **Contracts** | Terms, payment terms, auto-renewal, SLA overrides, and a rate card of per-seat monthly or hourly rates with effective dates. Renewals due in 30, 60 or 90 days. |
| **Pipeline** | Deals by stage on a board or a list, a weighted forecast, win and lose. Winning makes a prospect a client and asks recruitment for the seats; renewal deals open themselves 90 days before a contract ends. |
| **Recruitment** | Headcount requests, candidates and applications that move forward only. The client approves a candidate in the portal before an offer. Hiring creates the staff member and a pending deployment; a no-show reopens the position. |
| **Staff** | Staff members (cost visible only with `rates.view`), deployments that start and end with the calendar, ending with a reason and an optional replacement, and the bench. |
| **Timesheets** | Weekly hours for hourly placements, sent to the client to approve or reject; a week left unanswered is deemed approved after the company's set number of days. |
| **Invoicing** | A monthly run builds one draft per contract: per-seat lines prorated by calendar day, split at rate changes, and approved hours not yet billed. Manual lines, tax, issue with yearly numbering, void, payment, overdue. |
| **Requests** | Client requests with public replies and internal notes, and SLA first-response and resolution targets. The clock runs 24/7, pauses while waiting on the client, and is replayed from the status history. |
| **Dashboards** | Workforce, accounts, finance (margin only with `rates.view`) and sales on the home page; a summary of what needs the client on the portal home. |

The rules are written down in [SPEC.md](SPEC.md), the words in [GLOSSARY.md](GLOSSARY.md), and the decisions with their trade-offs in [docs/adr](docs/adr).

## Stack

- **API:** .NET 10, ASP.NET Core minimal APIs organised as vertical slices (one file per use case), EF Core 10 on PostgreSQL. ASP.NET Core Identity with an HTTP-only cookie and header antiforgery. Every error is an RFC 9457 ProblemDetails response. There is no MediatR and no repositories.
- **Tenancy:** two named EF Core query filters (company, then client data scope) applied centrally, plus a `SaveChanges` interceptor that stamps and guards the company on every write.
- **Web:** React 19, Vite, TypeScript, TanStack Router and Query, React Aria Components, React Hook Form with Zod, and Tailwind CSS. Types are generated from the API's OpenAPI document.
- **Local orchestration:** .NET Aspire runs PostgreSQL, the migration and seed step, the API and the Vite dev server, plus optional Authentik.
- **Tests:**
  - xUnit v3 unit tests for the domain and the pure calculators (proration, SLA clock, client health);
  - integration tests through the HTTP API against a real PostgreSQL in Testcontainers;
  - Vitest with Testing Library and MSW for the pages.

## Run it locally

You need the .NET 10 SDK, Node 24, Docker and the [Aspire CLI](https://learn.microsoft.com/dotnet/aspire/cli/install).

```bash
cd src/web && npm ci && cd ../..
aspire run --apphost src/OutsourceCrm.AppHost
```

- Web app: <http://localhost:5173>
- API: <http://localhost:5080> (OpenAPI reference at `/scalar` in development)
- Aspire dashboard: the link printed in the terminal

The first run creates the `outsourcecrm-postgres` container and the `outsourcecrm-pgdata` volume, applies migrations and seeds the demo. Stop with `aspire stop`.

### Demo accounts

The sign-in page lists every demo account for one-click sign-in. All share the password `Demo-Password-2026`.

| Account | Role | Sees |
|---|---|---|
| owner@harborpine.demo | Owner | Everything at Harbor & Pine Outsourcing |
| admin@harborpine.demo | Admin | Everything except issuing invoices |
| accounts@harborpine.demo | Account Manager | Only the clients on their account teams |
| sales@harborpine.demo | Sales | Pipeline, clients and contracts |
| recruiting@harborpine.demo | Recruiter | Recruitment and staff |
| finance@harborpine.demo | Finance | Invoicing, rates and margin |
| support@harborpine.demo | Support Agent | Requests for the clients on their teams |
| owner@meridiantalent.demo | Owner | A second company, to show tenant isolation |
| rosa.field@brightwater.demo | Client Admin (portal) | Brightwater Logistics' portal |
| ken.ito@brightwater.demo | Client Finance (portal) | Brightwater's invoices and team |

The demo holds a year of history: about 70 placed staff with joiners and leavers, twelve months of invoices (one client slow to pay), timesheets, deals, recruitment in progress and a request queue with one breached SLA. Dates are relative to the day it was seeded.

To start again from a fresh demo:

```bash
aspire stop
docker rm -f outsourcecrm-postgres
docker volume rm outsourcecrm-pgdata
```

### Optional: company SSO with Authentik

Authentik runs as an extra OpenID Connect sign-in. It links to existing users by verified email; roles stay in this system ([ADR 0003](docs/adr)). It is off by default. To turn it on, set the AppHost's configuration and its two secret parameters, then run as usual:

```bash
cd src/OutsourceCrm.AppHost
dotnet user-secrets set "Authentik:Enabled" "true"
dotnet user-secrets set "Parameters:authentik-secret-key" "<a long random string>"
dotnet user-secrets set "Parameters:authentik-admin-password" "<an admin password>"
```

The AppHost then starts `outsourcecrm-authentik-server` and `outsourcecrm-authentik-worker`, with a database on the same PostgreSQL. Authentik is at <http://localhost:9000>. The blueprint in `src/OutsourceCrm.AppHost/authentik/blueprints` creates the application and an SSO user `priya.sso` (password `Demo-Password-2026`) linked to `accounts@harborpine.demo`. The sign-in page then shows **Sign in with company SSO**.

Only a verified email links an SSO account, and Authentik's own email mapping never reports one as verified. The blueprint's mapping treats an address as verified when the Authentik user has the attribute `email_verified: true`; set it for each person an admin has checked. SSO is for staff who have accepted their invitation; portal users sign in with their own password.

## Tests

```bash
dotnet test --solution OutsourceCrm.slnx
cd src/web && npm test
```

The .NET integration tests need Docker running; Testcontainers starts a throwaway PostgreSQL. Background jobs (renewals, deployment dates, deemed approvals, SLA breaches) are tested by running them directly against a fake clock.

After changing an endpoint, rebuild the API (it writes `src/web/src/api/openapi.json`) and run `npm run api:types` in `src/web`. CI fails if either file is out of date.

## Build and deploy

GitHub Actions (`.github/workflows/ci.yml`) builds and tests the API, checks the OpenAPI document and generated types, lints, type-checks, tests and builds the web app, and builds the container image.

The `Dockerfile` produces one image that serves the API and the built web app from the same origin. Run the same image with the argument `migrate` to apply migrations before starting a new version; set `ConnectionStrings__crm`. Demo seeding runs only when `Demo__Enabled=true`.

## Layout

```
src/
  OutsourceCrm.Api/              The API: Features/<Module>/ holds one file per use case, plus Infrastructure/
  OutsourceCrm.AppHost/          Aspire orchestration (and the optional Authentik blueprint)
  OutsourceCrm.ServiceDefaults/  Health checks, telemetry, resilience
  web/                           The React app: src/features/<module>, src/routes (file-based)
tests/
  OutsourceCrm.UnitTests/        Domain rules and calculators
  OutsourceCrm.IntegrationTests/ The HTTP API against PostgreSQL
docs/
  adr/                           Architecture decisions
  SLICES.md                      The build order, slice by slice
```

## Not in scope

- One currency per company (ADR 0005), with no exchange rates.
- SLA clocks run 24/7, with no business-hours calendars (ADR 0006).
- No email delivery: invitation links are returned to the person who invites, and logged in development.
