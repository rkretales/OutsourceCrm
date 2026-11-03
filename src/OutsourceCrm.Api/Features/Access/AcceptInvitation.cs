using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Access;

/// <summary>POST /api/invitations/{token}/accept: the invitee sets their password. Anonymous; the token is the credential.</summary>
internal static class AcceptInvitation
{
    public sealed record Request([property: Required, MinLength(PasswordPolicy.MinimumLength)] string Password);

    public static async Task<Results<NoContent, NotFound>> Handle(
        string token, Request request, CrmDbContext db, UserManager<AppUser> userManager, TimeProvider clock, CancellationToken ct)
    {
        // No company is in scope for an anonymous caller, so this lookup deliberately crosses companies;
        // the token hash identifies exactly one invitation and, through it, the company.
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
            (await userManager.AddPasswordAsync(user, request.Password)).ThrowIfFailed("password");
            invitation.Accept(now);
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.NoContent();
    }
}
