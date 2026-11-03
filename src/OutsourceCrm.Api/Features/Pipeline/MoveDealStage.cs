using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Pipeline;

/// <summary>POST /api/deals/{id}/stage: moves an open deal between the open stages, in either direction.</summary>
internal static class MoveDealStage
{
    public sealed record Request(DealStage Stage);

    public static async Task<Results<NoContent, NotFound>> Handle(Guid id, Request request, CrmDbContext db, CancellationToken ct)
    {
        var deal = await db.Deals.SingleOrDefaultAsync(d => d.Id == id, ct);
        if (deal is null)
        {
            return TypedResults.NotFound();
        }

        deal.MoveTo(request.Stage);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
