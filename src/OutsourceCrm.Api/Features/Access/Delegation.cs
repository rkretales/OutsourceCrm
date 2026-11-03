using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Access;

/// <summary>
/// A user can hand out only access they already hold. Without this, anyone with <c>admin.roles</c>
/// and <c>admin.users</c> could build a role with any permission and give it to themselves.
/// An internal user is checked on internal permissions only: they never hold portal permissions, yet
/// grant them to client users. A portal user (a Client Admin inviting colleagues) is checked on all.
/// </summary>
internal static class Delegation
{
    public static void EnsureCanGrant(EffectiveAccess actor, UserKind actorKind, IEnumerable<string> permissions)
    {
        var notHeld = permissions
            .Where(p => (actorKind == UserKind.Portal || Permissions.Find(p)?.Kind == UserKind.Internal) && !actor.Has(p))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();
        if (notHeld.Count > 0)
        {
            throw new AccessDeniedException($"You can only grant permissions you hold yourself. You do not hold: {string.Join(", ", notHeld)}.");
        }
    }
}

internal static class UserRoles
{
    /// <summary>Loads the requested roles, refusing unknown ids and roles meant for the other kind of user.</summary>
    public static async Task<List<Role>> ResolveAsync(CrmDbContext db, IReadOnlyList<Guid> roleIds, UserKind kind, CancellationToken ct)
    {
        var roles = await db.Roles.Where(r => roleIds.Contains(r.Id)).ToListAsync(ct);
        if (roles.Count != roleIds.Distinct().Count())
        {
            throw new FieldValidationException("roleIds", ["One or more roles do not exist."]);
        }

        if (roles.Any(r => r.Kind != kind))
        {
            var noun = kind == UserKind.Internal ? "an internal" : "a portal";
            throw new FieldValidationException("roleIds", [$"{noun} user can only hold {kind.ToString().ToLowerInvariant()} roles."]);
        }

        return roles;
    }
}
