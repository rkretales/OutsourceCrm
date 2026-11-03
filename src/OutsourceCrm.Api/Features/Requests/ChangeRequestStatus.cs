using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Requests;

/// <summary>POST /api/requests/{id}/status: moves a request on. Waiting on the client needs a public reply first.</summary>
internal static class ChangeRequestStatus
{
    public sealed record Request(RequestStatus Status);

    public static async Task<Results<NoContent, NotFound>> Handle(Guid id, Request request, CrmDbContext db, TimeProvider clock, CancellationToken ct)
    {
        var clientRequest = await db.Requests.Include(r => r.Messages).Include(r => r.History).SingleOrDefaultAsync(r => r.Id == id, ct);
        if (clientRequest is null)
        {
            return TypedResults.NotFound();
        }

        clientRequest.MoveTo(request.Status, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
