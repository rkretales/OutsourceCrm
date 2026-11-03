# Permissions are fixed in code; roles are data; data scope sits on the role

Endpoints check **permissions**, never role names. The permission catalogue is a static list in code (`clients.view`, `invoices.issue`, ...), so a check can never refer to something that does not exist. **Roles** are rows that bundle permissions, which lets each company edit the defaults or create its own without a deploy. A user's effective permissions are the union of their roles' permissions. Internal and portal permissions are separate sets, and a role can only hold one kind.

Each internal role also has a **data scope**: *all clients* or *assigned clients*, meaning those whose account team includes the user. Where a user's roles differ, the widest scope wins. Like company isolation, data scope is applied centrally through a query filter on client-owned data, not in each endpoint. Portal users are always scoped to their one client.

## Considered options

- **Role-name checks (`[Authorize(Roles = "Finance")]`)**: these break as soon as a company renames a role or builds a custom one.
- **Per-record ACLs**: far more flexible than any outsourcing company needs, and impossible to explain on one admin screen.
