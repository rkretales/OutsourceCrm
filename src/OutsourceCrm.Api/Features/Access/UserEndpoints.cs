using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Access;

public enum UserStatus
{
    Invited,
    Active,
    Deactivated,
}

/// <summary>Routes for user administration. The larger slices live in their own files (InviteUser, ChangeUser, AcceptInvitation).</summary>
internal static class UserEndpoints
{
    public static void MapUsers(this RouteGroupBuilder api)
    {
        var users = api.MapGroup("/users").WithTags("Users").RequirePermission(Permissions.AdminUsers);
        users.MapGet("/", ListUsers);
        users.MapPost("/", InviteUser.Handle);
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
            u.Id, u.Email!, u.DisplayName, u.Kind, u.ClientId, StatusOf(u), [.. rolesByUser[u.Id].OrderBy(r => r.Name)]))];
    }

    /// <summary>Replaces a pending invitation (for example, an expired one) with a new link; earlier links stop working.</summary>
    private static async Task<Results<Ok<InviteUser.Response>, NotFound>> ReissueInvitation(
        Guid id, HttpContext http, CrmDbContext db, TimeProvider clock, IOptions<AppOptions> app, CancellationToken ct)
    {
        var user = await db.CompanyUsers.SingleOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return TypedResults.NotFound();
        }

        if (StatusOf(user) != UserStatus.Invited)
        {
            throw new DomainException("Only a user who has not yet accepted their invitation can be sent a new one.");
        }

        db.RemoveRange(await db.Set<Invitation>().Where(i => i.UserId == id).ToListAsync(ct));
        var (invitation, token) = Invitation.Issue(user, clock.GetUtcNow());
        db.Add(invitation);
        await db.SaveChangesAsync(ct);

        var link = $"{app.Value.PublicOrigin(http.Request)}/accept-invitation/{token}";
        return TypedResults.Ok(new InviteUser.Response(user.Id, user.Email!, link, invitation.ExpiresAt));
    }

    internal static UserStatus StatusOf(AppUser user) =>
        !user.IsActive ? UserStatus.Deactivated : user.PasswordHash is null ? UserStatus.Invited : UserStatus.Active;
}
