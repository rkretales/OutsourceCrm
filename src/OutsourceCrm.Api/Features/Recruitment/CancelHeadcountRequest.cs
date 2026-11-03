using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

/// <summary>POST /api/headcount-requests/{id}/cancel: the client no longer needs the people.</summary>
internal static class CancelHeadcountRequest
{
    public static async Task<Results<NoContent, NotFound>> Handle(Guid id, CrmDbContext db, CancellationToken ct)
    {
        var request = await db.HeadcountRequests.SingleOrDefaultAsync(r => r.Id == id, ct);
        if (request is null)
        {
            return TypedResults.NotFound();
        }

        request.Cancel();
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
