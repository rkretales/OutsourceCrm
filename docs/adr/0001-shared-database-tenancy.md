# Companies share one database, isolated by `CompanyId` and EF Core query filters

Every company-owned table carries a `CompanyId`. The current company comes from the signed-in user's claims, never from the URL or request body. Isolation is enforced in one place: an EF Core global query filter on every company-owned entity, plus a `SaveChanges` interceptor that stamps `CompanyId` on new rows and rejects any change to a row of another company. Endpoints never filter by company by hand, and integration tests prove that a user of one company gets 404 on another company's records.

## Considered options

- **Database or schema per company**: stronger isolation, but migrations, connection management and cross-company operations (seeding, support) multiply. That is out of proportion for this product's scale.
- **Postgres row-level security**: a second line of defence worth adding later. It is not the primary mechanism because EF Core filters keep the rule visible in C# and testable without database roles.

## Consequences

- Work that runs outside a signed-in request (seeding, the company-creation command, background jobs) sets the company explicitly with `CompanyScope.Enter(companyId)`. With no scope, company-owned queries return nothing and updates throw: the system fails closed.
- The few reads that must cross companies, such as finding an invitation by its token before anyone is signed in, use `IgnoreQueryFilters([CrmDbContext.CompanyFilter])`. Code review can search for that call.
- **Users are the exception to the read filter.** ASP.NET Core Identity looks users up by email, and validates session cookies, before any company is known. So `AppUser` is `ICompanyOwned`, and the interceptor guards writes to it, but it has no global query filter. Application code reads users through `CrmDbContext.CompanyUsers`, which applies the same company condition. Using `Users` directly outside Identity is a review finding.
- Unique indexes on company-owned data include `CompanyId` (e.g. invoice numbers are unique per company). Email addresses are the exception: they are unique system-wide, because sign-in takes only an email.
