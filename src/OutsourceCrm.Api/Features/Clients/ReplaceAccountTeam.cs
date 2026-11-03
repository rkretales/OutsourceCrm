using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Clients;

/// <summary>PUT /api/clients/{id}/account-team: sets who is on the team. The account manager is always kept, listed or not.</summary>
internal static class ReplaceAccountTeam
{
    public sealed record Request([property: Required] IReadOnlyList<Guid> UserIds);

    public static async Task<Results<NoContent, NotFound>> Handle(Guid id, Request request, CrmDbContext db, CancellationToken ct)
    {
        var client = await db.Clients.SingleOrDefaultAsync(c => c.Id == id, ct);
        if (client is null)
        {
            return TypedResults.NotFound();
        }

        await ClientRules.EnsureInternalUsersAsync(db, request.UserIds, "userIds", ct);
        client.ReplaceTeam(request.UserIds);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
