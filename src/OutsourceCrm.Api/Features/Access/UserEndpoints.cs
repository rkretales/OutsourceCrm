using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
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

internal static partial class UserEndpoints
{
    public static void MapUsers(this RouteGroupBuilder api)
    {
        var users = api.MapGroup("/users").WithTags("Users").RequirePermission(Permissions.AdminUsers);
        users.MapGet("/", ListUsers);
        users.MapPost("/", InviteUser);
        users.MapPatch("/{id:guid}", ChangeUser);

        api.MapPost("/invitations/{token}/accept", AcceptInvitation).WithTags("Users").AllowAnonymous();
    }

    public sealed record UserRoleSummary(Guid Id, string Name);

    public sealed record UserResponse(
        Guid Id, string Email, string DisplayName, UserKind Kind, Guid? ClientId, UserStatus Status, IReadOnlyList<UserRoleSummary> Roles);

    public sealed record InviteUserRequest(
        [property: Required, EmailAddress, MaxLength(256)] string Email,
        [property: Required, MaxLength(200)] string DisplayName,
        IReadOnlyList<Guid> RoleIds);

    public sealed record InvitedUserResponse(Guid Id, string Email, string InvitationLink, DateTimeOffset ExpiresAt);

    public sealed record ChangeUserRequest(IReadOnlyList<Guid>? RoleIds = null, bool? IsActive = null);

    public sealed record AcceptInvitationRequest([property: Required, MinLength(12)] string Password);

    private static async Task<IReadOnlyList<UserResponse>> ListUsers(CrmDbContext db, CancellationToken ct)
    {
        var users = await db.CompanyUsers.OrderBy(u => u.DisplayName).ToListAsync(ct);
        var roles = await db.UserRoles
            .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, Role = new UserRoleSummary(r.Id, r.Name) })
            .ToListAsync(ct);
        var rolesByUser = roles.ToLookup(r => r.UserId, r => r.Role);

        return [.. users.Select(u => new UserResponse(
            u.Id, u.Email!, u.DisplayName, u.Kind, u.ClientId, StatusOf(u), [.. rolesByUser[u.Id].OrderBy(r => r.Name)]))];
    }

    private static async Task<Results<Created<InvitedUserResponse>, ProblemHttpResult, ForbidHttpResult>> InviteUser(
        InviteUserRequest request, HttpContext http, CrmDbContext db, UserManager<AppUser> userManager,
        CurrentUser current, TimeProvider clock, ILogger<Invitation> logger, CancellationToken ct)
    {
        if (await userManager.FindByEmailAsync(request.Email) is not null)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: "Email already in use",
                detail: "Someone already has an account with that email address.");
        }

        var roles = await RolesForAsync(db, request.RoleIds, UserKind.Internal, ct);
        if (roles.Any(r => r.IsLocked) && !await IsOwnerAsync(db, current.UserId, roles.Single(r => r.IsLocked).Id, ct))
        {
            return TypedResults.Forbid();
        }

        var user = AppUser.CreateInternal(current.CompanyId, request.Email.Trim(), request.DisplayName.Trim());
        var created = await userManager.CreateAsync(user);
        if (!created.Succeeded)
        {
            throw new DomainException(string.Join(" ", created.Errors.Select(e => e.Description)));
        }

        db.UserRoles.AddRange(roles.Select(r => UserRole.Assign(user.Id, r)));
        var (invitation, token) = Invitation.Issue(user, clock.GetUtcNow());
        db.Add(invitation);
        await db.SaveChangesAsync(ct);

        // There is no email delivery (SPEC non-goal): the admin passes the link on, and development logs it.
        var link = $"{PublicOrigin(http)}/accept-invitation/{token}";
        LogInvitation(logger, user.Email!, link);
        return TypedResults.Created($"/api/users/{user.Id}", new InvitedUserResponse(user.Id, user.Email!, link, invitation.ExpiresAt));
    }

    private static async Task<Results<NoContent, NotFound, ForbidHttpResult>> ChangeUser(
        Guid id, ChangeUserRequest request, CrmDbContext db, UserManager<AppUser> userManager,
        CurrentUser current, CancellationToken ct)
    {
        var user = await db.CompanyUsers.SingleOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return TypedResults.NotFound();
        }

        var ownerRole = await db.Roles.SingleAsync(r => r.IsLocked, ct);
        var currentRoles = await db.UserRoles.Where(ur => ur.UserId == id).ToListAsync(ct);
        var wasOwner = currentRoles.Any(ur => ur.RoleId == ownerRole.Id);

        if (request.RoleIds is { } roleIds)
        {
            var roles = await RolesForAsync(db, roleIds, user.Kind, ct);
            var isOwner = roles.Any(r => r.Id == ownerRole.Id);
            if (isOwner != wasOwner && !await IsOwnerAsync(db, current.UserId, ownerRole.Id, ct))
            {
                return TypedResults.Forbid();
            }

            if (wasOwner && !isOwner)
            {
                await GuardAnotherActiveOwnerAsync(db, ownerRole.Id, id, ct);
            }

            db.UserRoles.RemoveRange(currentRoles);
            db.UserRoles.AddRange(roles.Select(r => UserRole.Assign(user.Id, r)));
        }

        if (request.IsActive is { } isActive && isActive != user.IsActive)
        {
            if (!isActive)
            {
                if (user.Id == current.UserId)
                {
                    throw new DomainException("You cannot deactivate your own account.");
                }

                if (wasOwner)
                {
                    await GuardAnotherActiveOwnerAsync(db, ownerRole.Id, id, ct);
                }

                user.Deactivate();
            }
            else
            {
                user.Reactivate();
            }

            // A new security stamp invalidates the user's existing session cookies on their next request.
            await userManager.UpdateSecurityStampAsync(user);
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound>> AcceptInvitation(
        string token, AcceptInvitationRequest request, CrmDbContext db, UserManager<AppUser> userManager, TimeProvider clock, CancellationToken ct)
    {
        // The invitee is not signed in, so no company is in scope yet; the token itself identifies the company.
        var hash = Invitation.Hash(token);
        var invitation = await db.Set<Invitation>()
            .IgnoreQueryFilters([CrmDbContext.CompanyFilter])
            .SingleOrDefaultAsync(i => i.TokenHash == hash, ct);
        var now = clock.GetUtcNow();
        if (invitation is null || !invitation.IsUsable(now) || await userManager.FindByIdAsync(invitation.UserId.ToString()) is not { } user)
        {
            return TypedResults.NotFound();
        }

        using (db.CompanyScope.Enter(invitation.CompanyId))
        {
            var result = await userManager.AddPasswordAsync(user, request.Password);
            if (!result.Succeeded)
            {
                throw new DomainException(string.Join(" ", result.Errors.Select(e => e.Description)));
            }

            invitation.Accept(now);
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.NoContent();
    }

    private static UserStatus StatusOf(AppUser user) =>
        !user.IsActive ? UserStatus.Deactivated : user.PasswordHash is null ? UserStatus.Invited : UserStatus.Active;

    private static async Task<List<Role>> RolesForAsync(CrmDbContext db, IReadOnlyList<Guid> roleIds, UserKind kind, CancellationToken ct)
    {
        var roles = await db.Roles.Where(r => roleIds.Contains(r.Id)).ToListAsync(ct);
        if (roles.Count != roleIds.Distinct().Count())
        {
            throw new DomainException("One or more roles do not exist.");
        }

        if (roles.Any(r => r.Kind != kind))
        {
            throw new DomainException($"A {kind.ToString().ToLowerInvariant()} user can only hold {kind.ToString().ToLowerInvariant()} roles.");
        }

        return roles;
    }

    // Only an Owner may grant or remove the Owner role, so admins cannot promote themselves.
    private static Task<bool> IsOwnerAsync(CrmDbContext db, Guid userId, Guid ownerRoleId, CancellationToken ct) =>
        db.UserRoles.AnyAsync(ur => ur.UserId == userId && ur.RoleId == ownerRoleId, ct);

    private static async Task GuardAnotherActiveOwnerAsync(CrmDbContext db, Guid ownerRoleId, Guid exceptUserId, CancellationToken ct)
    {
        var anotherOwner = await db.UserRoles
            .Where(ur => ur.RoleId == ownerRoleId && ur.UserId != exceptUserId)
            .Join(db.CompanyUsers.Where(u => u.IsActive), ur => ur.UserId, u => u.Id, (_, u) => u.Id)
            .AnyAsync(ct);
        if (!anotherOwner)
        {
            throw new DomainException("A company needs at least one active Owner.");
        }
    }

    // Behind the Vite dev proxy the Host header is the API's, but the browser's Origin is the app's.
    private static string PublicOrigin(HttpContext http) =>
        http.Request.Headers.Origin.FirstOrDefault() is { Length: > 0 } origin ? origin : $"{http.Request.Scheme}://{http.Request.Host}";

    [LoggerMessage(Level = LogLevel.Information, Message = "Invitation for {Email}: {Link}")]
    private static partial void LogInvitation(ILogger logger, string email, string link);
}
