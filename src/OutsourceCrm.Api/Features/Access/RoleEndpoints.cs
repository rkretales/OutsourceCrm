using System.ComponentModel.DataAnnotations;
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
        roles.MapPost("/", CreateRole);
        roles.MapPut("/{id:guid}", ChangeRole);
        roles.MapDelete("/{id:guid}", DeleteRole);
    }

    public sealed record RoleResponse(
        Guid Id, string Name, UserKind Kind, DataScope DataScope, bool IsLocked, IReadOnlyList<string> Permissions, int UserCount);

    public sealed record CreateRoleRequest(
        [property: Required, MaxLength(100)] string Name, UserKind Kind, DataScope DataScope, [property: Required] IReadOnlyList<string> Permissions);

    public sealed record ChangeRoleRequest(
        [property: Required, MaxLength(100)] string Name, DataScope DataScope, [property: Required] IReadOnlyList<string> Permissions);

    private static async Task<Results<Created<RoleResponse>, ProblemHttpResult>> CreateRole(
        CreateRoleRequest request, CrmDbContext db, CurrentUser current, UserAccess access, CancellationToken ct)
    {
        if (await NameTakenAsync(db, request.Name, exceptId: null, ct))
        {
            return NameConflict(request.Name);
        }

        Delegation.EnsureCanGrant(await access.GetAsync(ct), UserKind.Internal, request.Permissions);

        var role = Role.Create(current.CompanyId, request.Name, request.Kind, request.DataScope, request.Permissions);
        db.Roles.Add(role);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/roles/{role.Id}",
            new RoleResponse(role.Id, role.Name, role.Kind, role.DataScope, role.IsLocked, role.Permissions, 0));
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> ChangeRole(
        Guid id, ChangeRoleRequest request, CrmDbContext db, UserAccess access, CancellationToken ct)
    {
        var role = await db.Roles.SingleOrDefaultAsync(r => r.Id == id, ct);
        if (role is null)
        {
            return TypedResults.NotFound();
        }

        if (await NameTakenAsync(db, request.Name, exceptId: id, ct))
        {
            return NameConflict(request.Name);
        }

        Delegation.EnsureCanGrant(await access.GetAsync(ct), UserKind.Internal, request.Permissions.Except(role.Permissions));
        role.Change(request.Name, request.DataScope, request.Permissions);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> DeleteRole(Guid id, CrmDbContext db, CancellationToken ct)
    {
        var role = await db.Roles.SingleOrDefaultAsync(r => r.Id == id, ct);
        if (role is null)
        {
            return TypedResults.NotFound();
        }

        role.EnsureEditable();
        var holders = await db.UserRoles.CountAsync(ur => ur.RoleId == id, ct);
        if (holders > 0)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: "Role in use",
                detail: $"{holders} {(holders == 1 ? "user holds" : "users hold")} this role. Move them to another role first.");
        }

        db.Roles.Remove(role);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }

    // Role names are citext, so this comparison (and the unique index) ignores case.
    private static Task<bool> NameTakenAsync(CrmDbContext db, string name, Guid? exceptId, CancellationToken ct)
    {
        var trimmed = name.Trim();
        return db.Roles.AnyAsync(r => r.Name == trimmed && r.Id != exceptId, ct);
    }

    private static ProblemHttpResult NameConflict(string name) => TypedResults.Problem(
        statusCode: StatusCodes.Status409Conflict, title: "Role name in use", detail: $"A role called \"{name.Trim()}\" already exists.");

    // Roles and the permission catalogue are bounded admin lists, so they are not paged (SPEC §2).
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
