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

        // Anything already breached is recorded before the clocks stop, so a resolved request's results are final (ADR 0006).
        var now = clock.GetUtcNow();
        var policy = await SlaPolicy.LoadAsync(db, [clientRequest], ct);
        clientRequest.RecordBreachesAsOf(policy.TargetsFor(clientRequest), now);
        clientRequest.MoveTo(request.Status, now);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
