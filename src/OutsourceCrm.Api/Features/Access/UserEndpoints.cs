using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Access;

/// <summary>Who to invite. Shared by every invitation route: internal users, client portal users and portal colleagues.</summary>
public sealed record InvitePersonRequest(
    [property: Required, EmailAddress, MaxLength(256)] string Email,
    [property: Required, MaxLength(200)] string DisplayName,
    [property: Required] IReadOnlyList<Guid> RoleIds);

/// <summary>Routes for user administration. The larger slices live in their own files (ChangeUser, AcceptInvitation).</summary>
internal static class UserEndpoints
{
    public static void MapUsers(this RouteGroupBuilder api)
    {
        var users = api.MapGroup("/users").WithTags("Users").RequirePermission(Permissions.AdminUsers);
        users.MapGet("/", ListUsers);
        users.MapPost("/", InviteUser);
        users.MapPatch("/{id:guid}", ChangeUser.Handle);
        users.MapPost("/{id:guid}/invitation", ReissueInvitation);

        api.MapPost("/invitations/{token}/accept", AcceptInvitation.Handle).WithTags("Users").AllowAnonymous();
    }

    public sealed record UserRoleSummary(Guid Id, string Name);

    public sealed record UserResponse(
        Guid Id, string Email, string DisplayName, UserKind Kind, Guid? ClientId, UserStatus Status, IReadOnlyList<UserRoleSummary> Roles);

    /// <summary>The internal users of a company are a bounded admin list, so it is not paged (SPEC §2).</summary>
    private static async Task<IReadOnlyList<UserResponse>> ListUsers(CrmDbContext db, CancellationToken ct)
    {
        var users = await db.CompanyUsers.Where(u => u.Kind == UserKind.Internal).OrderBy(u => u.DisplayName).ToListAsync(ct);
        var roles = await db.UserRoles
            .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, Role = new UserRoleSummary(r.Id, r.Name) })
            .ToListAsync(ct);
        var rolesByUser = roles.ToLookup(r => r.UserId, r => r.Role);

        return [.. users.Select(u => new UserResponse(
            u.Id, u.Email!, u.DisplayName, u.Kind, u.ClientId, u.Status, [.. rolesByUser[u.Id].OrderBy(r => r.Name)]))];
    }

    private static async Task<Created<InvitedUser>> InviteUser(
        InvitePersonRequest request, UserInvitations invitations, CurrentUser current, CancellationToken ct)
    {
        var user = AppUser.CreateInternal(current.CompanyId, request.Email.Trim(), request.DisplayName.Trim());
        var invited = await invitations.InviteAsync(user, request.RoleIds, ct);
        return TypedResults.Created($"/api/users/{invited.Id}", invited);
    }

    private static async Task<Results<Ok<InvitedUser>, NotFound>> ReissueInvitation(
        Guid id, CrmDbContext db, UserInvitations invitations, CancellationToken ct)
    {
        var user = await db.CompanyUsers.SingleOrDefaultAsync(u => u.Id == id, ct);
        return user is null ? TypedResults.NotFound() : TypedResults.Ok(await invitations.ReissueAsync(user, ct));
    }
}
