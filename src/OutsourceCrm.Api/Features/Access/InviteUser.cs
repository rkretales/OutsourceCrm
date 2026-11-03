using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Access;

/// <summary>POST /api/users: create an internal user with roles and a one-time invitation link.</summary>
internal static partial class InviteUser
{
    public sealed record Request(
        [property: Required, EmailAddress, MaxLength(256)] string Email,
        [property: Required, MaxLength(200)] string DisplayName,
        [property: Required] IReadOnlyList<Guid> RoleIds);

    public sealed record Response(Guid Id, string Email, string InvitationLink, DateTimeOffset ExpiresAt);

    public static async Task<Results<Created<Response>, ProblemHttpResult, ForbidHttpResult>> Handle(
        Request request, HttpContext http, CrmDbContext db, UserManager<AppUser> userManager, CurrentUser current, UserAccess access,
        TimeProvider clock, IOptions<AppOptions> app, IHostEnvironment environment, ILogger<Invitation> logger, CancellationToken ct)
    {
        // Email addresses are unique across all companies, because sign-in has no company picker (SPEC §3).
        // The message is the same whichever company holds the address, and names nobody.
        if (await userManager.FindByEmailAsync(request.Email) is not null)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: "Email already in use",
                detail: "That email address already has an account.");
        }

        var roles = await UserRoles.ResolveAsync(db, request.RoleIds, UserKind.Internal, ct);
        if (roles.FirstOrDefault(r => r.IsLocked) is { } ownerRole && !await OwnerRules.IsOwnerAsync(db, current.UserId, ownerRole, ct))
        {
            return TypedResults.Forbid();
        }

        Delegation.EnsureCanGrant(await access.GetAsync(ct), roles.SelectMany(r => r.Permissions));

        var user = AppUser.CreateInternal(current.CompanyId, request.Email.Trim(), request.DisplayName.Trim());
        (await userManager.CreateAsync(user)).ThrowIfFailed("email");
        db.UserRoles.AddRange(roles.Select(r => UserRole.Assign(user.Id, r)));
        var (invitation, token) = Invitation.Issue(user, clock.GetUtcNow());
        db.Add(invitation);
        await db.SaveChangesAsync(ct);

        // There is no email delivery (a SPEC non-goal): the admin passes the link on. The link is a
        // credential, so it reaches the log only in development, where it saves copying it from the UI.
        var link = $"{app.Value.PublicOrigin(http.Request)}/accept-invitation/{token}";
        if (environment.IsDevelopment())
        {
            LogInvitation(logger, user.Email!, link);
        }

        return TypedResults.Created($"/api/users/{user.Id}", new Response(user.Id, user.Email!, link, invitation.ExpiresAt));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Invitation for {Email}: {Link}")]
    private static partial void LogInvitation(ILogger logger, string email, string link);
}
