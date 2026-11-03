using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Access;

/// <summary>PATCH /api/users/{id}: replace a user's roles, or deactivate or reactivate them.</summary>
internal static class ChangeUser
{
    public sealed record Request(IReadOnlyList<Guid>? RoleIds = null, bool? IsActive = null);

    public static async Task<Results<NoContent, NotFound, ForbidHttpResult>> Handle(
        Guid id, Request request, CrmDbContext db, UserManager<AppUser> userManager, CurrentUser current, UserAccess access,
        CancellationToken ct)
    {
        var user = await db.CompanyUsers.SingleOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return TypedResults.NotFound();
        }

        return await db.InTransactionAsync(() => ApplyAsync(user, request, db, userManager, current, access, ct), ct);
    }

    private static async Task<Results<NoContent, NotFound, ForbidHttpResult>> ApplyAsync(
        AppUser user, Request request, CrmDbContext db, UserManager<AppUser> userManager, CurrentUser current, UserAccess access,
        CancellationToken ct)
    {
        var id = user.Id;
        var ownerRole = await OwnerRules.OwnerRoleAsync(db, ct);
        await OwnerRules.SerializeOwnerChangesAsync(db, ownerRole, ct);

        var currentRoles = await db.UserRoles.Where(ur => ur.UserId == id).ToListAsync(ct);
        var wasOwner = currentRoles.Any(ur => ur.RoleId == ownerRole.Id);
        var roles = request.RoleIds is { } roleIds ? await UserRoles.ResolveAsync(db, roleIds, user.Kind, ct) : null;
        var willBeOwner = roles?.Any(r => r.Id == ownerRole.Id) ?? wasOwner;
        var isActiveChanging = request.IsActive is { } active && active != user.IsActive;

        // Changing who is an Owner, or an Owner's access, is reserved to Owners.
        if ((willBeOwner != wasOwner || (wasOwner && isActiveChanging)) && !await OwnerRules.IsOwnerAsync(db, current.UserId, ownerRole, ct))
        {
            return TypedResults.Forbid();
        }

        if (roles is not null)
        {
            if (wasOwner && !willBeOwner)
            {
                await OwnerRules.EnsureAnotherActiveOwnerAsync(db, ownerRole, id, ct);
            }

            // Only roles being added need checking: keeping a role the admin could not grant is fine.
            var added = roles.Where(r => currentRoles.All(ur => ur.RoleId != r.Id));
            Delegation.EnsureCanGrant(await access.GetAsync(ct), UserKind.Internal, added.SelectMany(r => r.Permissions));

            db.UserRoles.RemoveRange(currentRoles);
            db.UserRoles.AddRange(roles.Select(r => UserRole.Assign(user.Id, r)));
        }

        if (isActiveChanging)
        {
            if (request.IsActive == false)
            {
                if (user.Id == current.UserId)
                {
                    throw new DomainException("You cannot deactivate your own account.");
                }

                if (wasOwner)
                {
                    await OwnerRules.EnsureAnotherActiveOwnerAsync(db, ownerRole, id, ct);
                }

                user.Deactivate();
            }
            else
            {
                user.Reactivate();
            }

            // A new security stamp invalidates the user's session cookies on their next request.
            (await userManager.UpdateSecurityStampAsync(user)).ThrowIfFailed("isActive");
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
