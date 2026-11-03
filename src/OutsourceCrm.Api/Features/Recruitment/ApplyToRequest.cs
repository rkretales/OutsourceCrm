using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

/// <summary>POST /api/headcount-requests/{id}/applications: puts a candidate forward for a request. Once per candidate per request.</summary>
internal static class ApplyToRequest
{
    public sealed record Request(Guid CandidateId);

    public sealed record Response(Guid Id);

    public static async Task<Results<Created<Response>, NotFound>> Handle(
        Guid id, Request request, CrmDbContext db, TimeProvider clock, CancellationToken ct)
    {
        var headcount = await db.HeadcountRequests.SingleOrDefaultAsync(r => r.Id == id, ct);
        if (headcount is null)
        {
            return TypedResults.NotFound();
        }

        if (!await db.Candidates.AnyAsync(c => c.Id == request.CandidateId, ct))
        {
            throw new FieldValidationException("candidateId", ["Choose a candidate from this company."]);
        }

        if (await db.Applications.AnyAsync(a => a.HeadcountRequestId == id && a.CandidateId == request.CandidateId, ct))
        {
            throw new ConflictException("Already applied", "This candidate has already applied to this request.");
        }

        var application = Application.Start(headcount, request.CandidateId, clock.GetUtcNow());
        db.Applications.Add(application);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/headcount-requests/{id}/applications", new Response(application.Id));
    }
}
