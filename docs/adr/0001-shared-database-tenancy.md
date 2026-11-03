# Companies share one database, isolated by `CompanyId` and EF Core query filters

Every company-owned table carries a `CompanyId`. The current company comes from the signed-in user's claims, never from the URL or request body. Isolation is enforced in one place: an EF Core global query filter on every company-owned entity, plus a `SaveChanges` interceptor that stamps `CompanyId` on new rows and rejects any change to a row of another company. Endpoints never filter by company by hand, and integration tests prove that a user of one company gets 404 on another company's records.

## Considered options

- **Database or schema per company**: stronger isolation, but migrations, connection management and cross-company operations (seeding, support) multiply. That is out of proportion for this product's scale.
- **Postgres row-level security**: a second line of defence worth adding later. It is not the primary mechanism because EF Core filters keep the rule visible in C# and testable without database roles.

## Consequences

- Admin-only work that must cross companies (seeding, the company-creation command) uses an explicitly named bypass, `IgnoreQueryFilters()`, that code review can search for.
- Unique indexes on company-owned data include `CompanyId` (e.g. invoice numbers are unique per company).
