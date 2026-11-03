using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Access;

internal static class RoleEndpoints
{
    public static void MapRoles(this RouteGroupBuilder api)
    {
        api.MapGet("/permissions", ListPermissions).WithTags("Roles").RequirePermission(Permissions.AdminRoles);

        var roles = api.MapGroup("/roles").WithTags("Roles").RequirePermission(Permissions.AdminRoles);
        roles.MapGet("/", ListRoles);
        roles.MapGet("/{id:guid}", GetRole);
    }

    public sealed record RoleResponse(
        Guid Id, string Name, UserKind Kind, DataScope DataScope, bool IsLocked, IReadOnlyList<string> Permissions, int UserCount);

    private static IReadOnlyList<Permission> ListPermissions() => Permissions.All;

    private static async Task<IReadOnlyList<RoleResponse>> ListRoles(CrmDbContext db, CancellationToken ct) =>
        await Project(db, db.Roles.OrderBy(r => r.Kind).ThenBy(r => r.Name)).ToListAsync(ct);

    private static async Task<Results<Ok<RoleResponse>, NotFound>> GetRole(Guid id, CrmDbContext db, CancellationToken ct) =>
        await Project(db, db.Roles.Where(r => r.Id == id)).SingleOrDefaultAsync(ct) is { } role
            ? TypedResults.Ok(role)
            : TypedResults.NotFound();

    private static IQueryable<RoleResponse> Project(CrmDbContext db, IQueryable<Role> roles) => roles.Select(r => new RoleResponse(
        r.Id, r.Name, r.Kind, r.DataScope, r.IsLocked, r.Permissions, db.UserRoles.Count(ur => ur.RoleId == r.Id)));
}
