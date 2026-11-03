# OutsourceCrm

Multi-tenant CRM for a staff-augmentation company, with a client portal. .NET 10 minimal API + React 19, run locally with Aspire.

- Business rules: [SPEC.md](SPEC.md). Read the section for the module before changing its behaviour.
- Domain words: [GLOSSARY.md](GLOSSARY.md). Name code, tests and UI copy with them.
- Why things are the way they are: [docs/adr](docs/adr). Read before changing tenancy, permissions, auth, billing or SLA timing.
- Build order and status: [docs/SLICES.md](docs/SLICES.md).

## Working loop

Test first at one of the agreed seams, then the code, then a conventional commit per green slice:
- the HTTP API in `tests/OutsourceCrm.IntegrationTests` (real PostgreSQL via Testcontainers; each test creates its own company);
- pure calculators and domain rules in `tests/OutsourceCrm.UnitTests`;
- background jobs run directly with `ActivatorUtilities.CreateInstance<TJob>(scope.ServiceProvider, new FakeTimeProvider(...))`;
- pages through `App` with MSW handlers in `src/web`.

Hourly jobs run across every company, so an integration test asserts only on its own company's records. Hires start today or later; arrange past work with `Placements.BackdateAsync`.

After changing an endpoint's shape: build the API (it writes `src/web/src/api/openapi.json`), then `npm run api:types` in `src/web`. CI fails on drift.

New migration: `dotnet ef migrations add <Name> --project src/OutsourceCrm.Api --output-dir Infrastructure/Persistence/Migrations`.

`aspire run` locks the API build output; `aspire stop` before building or testing.

## API conventions

- **Slices:** a use case with rules gets its own file (`Features/<Module>/<Verb><Noun>.cs`, with a `Request`, a `Response` and a `Handle`). Trivial reads stay in `<Module>Endpoints.cs`. Handlers return `TypedResults`.
- **Errors are exceptions the handlers map to ProblemDetails:**
  - `FieldValidationException(field, …)` gives a 400 keyed by field (nested: `rateLines[0].rate`);
  - `DomainException` gives a 400 with `detail`;
  - `ConflictException` gives a 409;
  - `AccessDeniedException` gives a 403.
  - A record outside the caller's company or data scope is a 404.
- **Tenancy is central:**
  - Entities implement `ICompanyOwned` and, when they belong to a client, `IClientOwned`. The query filters and the interceptor do the rest; handlers never filter by `CompanyId`.
  - `IgnoreQueryFilters([CrmDbContext.ClientFilter])` is for rules that span clients (one offer per candidate, the bench) and always carries a comment saying why.
  - Jobs go through `db.ForEachCompanyAsync`.
- **Time:** `TimeProvider` for instants; `CompanyCalendar` for "today" in the company's time zone.
- **Concurrency:** an aggregate that can be raced carries an `int Version` concurrency token, bumped by every domain method. A lost race becomes a 409.
- **Money:** `numeric(18,2)`, validated with `Money.Positive` / `Money.NonNegative`, and rounded with `Proration.Round` (half away from zero).
- **Permissions:** constants in `Permissions`, required per route with `.RequirePermission(...)`. Staff cost and margin are returned only to holders of `rates.view`.

## EF Core gotchas

- Order and filter before projecting into a record; EF cannot translate an `OrderBy` on a member of the projected row.
- A collection expression inside a LINQ expression tree fails to compile (CS9175). Hoist `db.X.IgnoreQueryFilters([...])` into a variable first.

## Web conventions

- Every API call goes through a feature `api.ts`: query factories and mutation hooks that invalidate what they change.
- Forms use React Hook Form + Zod and map server errors with `applyServerErrors`.
- Inputs are React Aria components from `src/components/ui` and `src/components/form`.
- Copy is plain and specific, in the glossary's words.
- Layout is calm: tokens from `src/styles/app.css`, WCAG AA contrast, every action reachable by keyboard and labelled for screen readers.
