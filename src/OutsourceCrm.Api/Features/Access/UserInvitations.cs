using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Access;

/// <summary>A new user's one-time link, returned to whoever invited them to pass on (there is no email delivery).</summary>
public sealed record InvitedUser(Guid Id, string Email, string InvitationLink, DateTimeOffset ExpiresAt);

/// <summary>
/// Creates an invited user with their roles and a one-time link to set a password. Every way of
/// adding a person (internal admin, client page, client portal) goes through here, so the rules for
/// email uniqueness, role kinds, delegation and the link live in one place.
/// </summary>
public sealed partial class UserInvitations(
    CrmDbContext db,
    UserManager<AppUser> userManager,
    UserAccess access,
    CurrentUser current,
    TimeProvider clock,
    IOptions<AppOptions> app,
    IHostEnvironment environment,
    IHttpContextAccessor http,
    ILogger<UserInvitations> logger)
{
    /// <summary>
    /// Invites <paramref name="user"/> (not yet saved) with the given roles.
    /// Throws <see cref="ConflictException"/> when the email already has an account,
    /// <see cref="FieldValidationException"/> for unknown or wrong-kind roles, and
    /// <see cref="AccessDeniedException"/> when the inviter could not grant those roles.
    /// </summary>
    public async Task<InvitedUser> InviteAsync(AppUser user, IReadOnlyList<Guid> roleIds, CancellationToken ct)
    {
        // Email addresses are unique across all companies, because sign-in has no company picker (SPEC §3).
        // The message is the same whichever company holds the address, and names nobody.
        if (await userManager.FindByEmailAsync(user.Email!) is not null)
        {
            throw new ConflictException("Email already in use", "That email address already has an account.");
        }

        var roles = await UserRoles.ResolveAsync(db, roleIds, user.Kind, ct);
        if (roles.FirstOrDefault(r => r.IsLocked) is { } ownerRole && !await OwnerRules.IsOwnerAsync(db, current.UserId, ownerRole, ct))
        {
            throw new AccessDeniedException("Only an Owner can grant the Owner role.");
        }

        Delegation.EnsureCanGrant(await access.GetAsync(ct), current.Kind, roles.SelectMany(r => r.Permissions));

        // Identity saves the user on its own, so the user, their roles and the invitation share one
        // transaction: a failure part-way never leaves a role-less user whose email is then "taken".
        var (invitation, token) = await db.InTransactionAsync(async () =>
        {
            (await userManager.CreateAsync(user)).ThrowIfFailed("email");
            db.UserRoles.AddRange(roles.Select(r => UserRole.Assign(user.Id, r)));
            var issued = Invitation.Issue(user, clock.GetUtcNow());
            db.Add(issued.Invitation);
            await db.SaveChangesAsync(ct);
            return issued;
        }, ct);

        return new InvitedUser(user.Id, user.Email!, LinkFor(token), invitation.ExpiresAt);
    }

    /// <summary>Replaces a pending invitation (for example, an expired one) with a new link; earlier links stop working.</summary>
    public async Task<InvitedUser> ReissueAsync(AppUser user, CancellationToken ct)
    {
        if (user.Status != UserStatus.Invited)
        {
            throw new DomainException("Only a user who has not yet accepted their invitation can be sent a new one.");
        }

        db.RemoveRange(await db.Set<Invitation>().Where(i => i.UserId == user.Id).ToListAsync(ct));
        var (invitation, token) = Invitation.Issue(user, clock.GetUtcNow());
        db.Add(invitation);
        await db.SaveChangesAsync(ct);
        return new InvitedUser(user.Id, user.Email!, LinkFor(token), invitation.ExpiresAt);
    }

    private string LinkFor(string token)
    {
        var link = $"{app.Value.PublicOrigin(http.HttpContext!.Request)}/accept-invitation/{token}";
        if (environment.IsDevelopment())
        {
            LogInvitationLink(logger, link);
        }

        return link;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Invitation link: {Link}")]
    private static partial void LogInvitationLink(ILogger logger, string link);
}
