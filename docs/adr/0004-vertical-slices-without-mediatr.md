# Vertical slices over EF Core, without MediatR or repositories

Code is organised by feature module (`Features/Access`, `Features/Invoicing`). A slice with real logic gets its own file, holding its request and response types, validation and handler (`Features/Access/ChangeUser.cs`). A module's `*Endpoints.cs` file maps its routes and holds only the trivial slices, such as list and get-by-id queries. Minimal API handlers call domain methods and `DbContext` directly. Business rules that are worth testing alone (proration, SLA clocks, stage transitions, health scoring) live in entities or small pure classes, and are unit-tested without a database.

## Considered options

- **MediatR**: indirection that adds a hop to every request and a licence question, while gaining nothing that endpoint filters and plain methods do not already give.
- **A repository layer over EF Core**: `DbContext` is already a unit of work with repositories (`DbSet<T>`). Wrapping it hides the query shape, and it would duplicate the central company and data-scope filters.
- **One file per endpoint, always**: a three-line list query in its own file is navigation without benefit.
