using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

/// <summary>
/// POST /api/applications/{id}/stage: moves an application forward. An offer needs the client's approval and a
/// request with a rate, and a candidate can hold only one offer (or hire) at a time.
/// </summary>
internal static class MoveApplicationStage
{
    public sealed record Request(ApplicationStage Stage);

    public static async Task<Results<NoContent, NotFound>> Handle(Guid id, Request request, CrmDbContext db, TimeProvider clock, CancellationToken ct)
    {
        var application = await db.Applications.SingleOrDefaultAsync(a => a.Id == id, ct);
        if (application is null)
        {
            return TypedResults.NotFound();
        }

        var headcount = await db.HeadcountRequests.SingleAsync(r => r.Id == application.HeadcountRequestId, ct);
        application.MoveTo(request.Stage, headcount, clock.GetUtcNow());

        if (request.Stage == ApplicationStage.Offer)
        {
            // Other clients' applications count too, so this looks past the caller's data scope.
            var committedElsewhere = await db.Applications.IgnoreQueryFilters([CrmDbContext.ClientFilter])
                .AnyAsync(a => a.CandidateId == application.CandidateId && a.Id != id
                    && (a.Stage == ApplicationStage.Offer || a.Stage == ApplicationStage.Hired), ct);
            if (committedElsewhere)
            {
                throw new DomainException("This candidate already holds an offer or a hire on another request.");
            }

            var candidate = await db.Candidates.SingleAsync(c => c.Id == application.CandidateId, ct);
            candidate.RecordOffer();
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
