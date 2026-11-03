using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Access;

/// <summary>Whether a role's permissions reach every client or only those on the user's account team.</summary>
public enum DataScope
{
    Assigned,
    All,
}

public static class DataScopes
{
    /// <summary>A user's scope is the widest of their roles'. No roles means the narrowest.</summary>
    public static DataScope Widest(IEnumerable<DataScope> scopes) =>
        scopes.Contains(DataScope.All) ? DataScope.All : DataScope.Assigned;
}

/// <summary>A named bundle of permissions, owned by one company (ADR 0002).</summary>
public sealed class Role : ICompanyOwned
{
    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public string Name { get; private set; } = "";
    public UserKind Kind { get; private set; }
    public DataScope DataScope { get; private set; }

    /// <summary>A locked role (Owner) cannot be edited or deleted, so a company can never lock itself out.</summary>
    public bool IsLocked { get; private set; }

    public List<string> Permissions { get; private set; } = [];

    private Role() { }

    public static Role Create(Guid companyId, string name, UserKind kind, DataScope dataScope, IEnumerable<string> permissions, bool isLocked = false)
    {
        var role = new Role { Id = Guid.CreateVersion7(), CompanyId = companyId, Kind = kind };
        role.Change(name, dataScope, permissions);
        role.IsLocked = isLocked;
        return role;
    }

    public void Change(string name, DataScope dataScope, IEnumerable<string> permissions)
    {
        EnsureEditable();
        var granted = permissions.Distinct().Order(StringComparer.Ordinal).ToList();
        var unknown = granted.Where(p => Access.Permissions.Find(p) is null).ToList();
        if (unknown.Count > 0)
        {
            throw new DomainException($"Unknown permission: {string.Join(", ", unknown)}.");
        }

        var wrongKind = granted.Where(p => Access.Permissions.Find(p)!.Kind != Kind).ToList();
        if (wrongKind.Count > 0)
        {
            throw new DomainException($"A {Kind.ToString().ToLowerInvariant()} role cannot hold {string.Join(", ", wrongKind)}.");
        }

        Name = name.Trim();
        // Portal users are always limited to their own client, so a portal role's scope is fixed.
        DataScope = Kind == UserKind.Portal ? DataScope.Assigned : dataScope;
        Permissions = granted;
    }

    public void EnsureEditable()
    {
        if (IsLocked)
        {
            throw new DomainException($"The {Name} role cannot be changed or deleted.");
        }
    }
}

/// <summary>Assigns a role to a user. A user may hold several roles.</summary>
public sealed class UserRole : ICompanyOwned
{
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }
    public Guid CompanyId { get; private set; }

    private UserRole() { }

    public static UserRole Assign(Guid userId, Role role) => new() { UserId = userId, RoleId = role.Id, CompanyId = role.CompanyId };
}
