using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Infrastructure.Auth;

/// <summary>What the signed-in user may do: the union of their roles' permissions and the widest data scope.</summary>
public sealed record EffectiveAccess(IReadOnlySet<string> Permissions, DataScope DataScope)
{
    public bool Has(string permission) => Permissions.Contains(permission);
}

/// <summary>
/// Loads the current user's access once per request. It is read from the database rather than the
/// cookie, so a role change applies on the user's next request instead of at their next sign-in.
/// </summary>
public sealed class UserAccess(CrmDbContext db, CurrentUser currentUser)
{
    private EffectiveAccess? _access;

    public async Task<EffectiveAccess> GetAsync(CancellationToken ct = default)
    {
        if (_access is not null)
        {
            return _access;
        }

        var roles = await db.UserRoles
            .Where(ur => ur.UserId == currentUser.UserId)
            .Join(db.Roles, ur => ur.RoleId, r => r.Id, (_, r) => new { r.Permissions, r.DataScope })
            .ToListAsync(ct);

        return _access = new EffectiveAccess(
            roles.SelectMany(r => r.Permissions).ToHashSet(StringComparer.Ordinal),
            DataScopes.Widest(roles.Select(r => r.DataScope)));
    }
}

internal sealed record PermissionRequirement(string Permission) : IAuthorizationRequirement;

internal sealed class PermissionHandler(UserAccess access) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated == true && (await access.GetAsync()).Has(requirement.Permission))
        {
            context.Succeed(requirement);
        }
    }
}

public static class PermissionEndpointExtensions
{
    /// <summary>Requires the signed-in user to hold <paramref name="permission"/>; otherwise the endpoint answers 403.</summary>
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string permission)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(policy => policy.AddRequirements(new PermissionRequirement(permission)));
}
