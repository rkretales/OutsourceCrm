# Slices

Each slice is a thin vertical cut (API + UI + tests), committed when green. A module ends with a code review against `SPEC.md`.

| # | Slice | Done |
|---|---|---|
| **0** | **Skeleton** | |
| 0.1 | Solution, Directory.Build.props (warnings as errors), Aspire AppHost, Postgres, API health endpoint, Vite app, test projects with Testcontainers fixture | ✓ |
| 0.2 | CI workflow (build, tests, lint, typecheck, OpenAPI types up to date), Dockerfile | ✓ |
| **1** | **Companies and access** | |
| 1.1 | Company, Identity users, sign-in/out with cookies and antiforgery, `GET me`, sign-in page | ✓ |
| 1.2 | Central company isolation (query filter + interceptor) with cross-company tests | ✓ |
| 1.3 | Permission catalogue, roles, permission checks on endpoints, default roles seeded per company | ✓ |
| 1.4 | Demo seed for both companies' users, demo sign-in endpoints, one-click buttons on the sign-in page | ✓ |
| 1.5 | Users admin: list, invite, accept invitation, change roles, deactivate | ✓ |
| 1.6 | Roles admin: custom roles, permission picker, Owner locked | ✓ |
| 1.7 | App shell: sidebar by permission, light/dark, portal shell for portal users | ✓ |
| **2** | **Clients** | |
| 2.1 | Clients list, create, detail; account manager | ✓ |
| 2.2 | Account team and the *Assigned* data scope filter | ✓ |
| 2.3 | Contacts | ✓ |
| 2.4 | Portal users: invite by internal user and by Client Admin | ✓ |
| **3** | **Contracts** | |
| 3.1 | Contracts with rate lines and effective dates (bill rates show under `contracts.view`; `rates.view` redaction starts with staff cost in module 6) | ✓ |
| 3.2 | Renewals due, auto-renew job, demo contracts (the 90-day renewal deal arrives with the pipeline in module 4) | ✓ |
| **4** | **Pipeline** | |
| 4.1 | Deals, stages, board and list, weighted forecast | ✓ |
| 4.2 | Win and lose; prospect → client; headcount request from won deals; renewal deals at 90 days (value estimated from the rate card until deployments exist) | ✓ |
| **5** | **Recruitment** | |
| 5.1 | Headcount requests (internal and portal), Awaiting contract / Open / Filled / Cancelled | ✓ |
| 5.2 | Candidates and applications, stage rules | ✓ |
| 5.3 | Portal: candidates submitted to client, approve and decline | ✓ |
| 5.4 | Hire → staff member + pending deployment; no-show | ✓ |
| **6** | **Staff and deployments** | |
| 6.1 | Staff members with staff cost (`rates.view`) | ✓ |
| 6.2 | Deployments: activation, ending with reason, cancellation; bench | ✓ |
| 6.3 | Portal: my team | ✓ |
| **7** | **Timesheets** | |
| 7.1 | Weekly timesheets: entry, validation, submit | ✓ |
| 7.2 | Portal approve and reject; deemed approval job | ✓ |
| **8** | **Invoicing** | |
| 8.1 | Proration and line calculation (domain, unit tested) | ✓ |
| 8.2 | Invoice run, drafts, manual lines, warnings | ✓ |
| 8.3 | Issue, numbering, void, payment, overdue | ✓ |
| 8.4 | Portal invoices | ✓ |
| **9** | **Requests and SLAs** | |
| 9.1 | Requests, messages (public and internal), statuses | ✓ |
| 9.2 | SLA clock, targets and contract overrides, at risk and breached | ✓ |
| 9.3 | Portal requests | ✓ |
| **10** | **Dashboards** | |
| 10.1 | Client health with reasons and override | ✓ |
| 10.2 | Financial, workforce, account health and sales dashboards | ✓ |
| 10.3 | Portal home | ✓ |
| 10.4 | Full 12-month demo history so dashboards look real | ✓ |
| **11** | **Authentik SSO** (optional Aspire resource, blueprint, OIDC sign-in linked by email) | ✓ |
| **12** | **Hardening**: accessibility pass, README, CLAUDE.md, final review | ✓ |
