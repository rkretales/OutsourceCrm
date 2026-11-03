using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Contracts;

/// <summary>PATCH /api/rate-lines/{id}: sets a rate's last day, usually before the role's new rate starts.</summary>
internal static class EndRateLine
{
    public sealed record Request(DateOnly EffectiveTo);

    public static async Task<Results<NoContent, NotFound>> Handle(Guid id, Request request, CrmDbContext db, CancellationToken ct)
    {
        var contract = await db.Contracts.Include(c => c.RateLines)
            .SingleOrDefaultAsync(c => c.RateLines.Any(l => l.Id == id), ct);
        if (contract is null)
        {
            return TypedResults.NotFound();
        }

        contract.EndRateLine(id, request.EffectiveTo);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
