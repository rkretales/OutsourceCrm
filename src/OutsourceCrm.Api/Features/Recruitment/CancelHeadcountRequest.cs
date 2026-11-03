using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Staff;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

/// <summary>POST /api/headcount-requests/{id}/cancel: the client no longer needs the people, so every open application is withdrawn.</summary>
internal static class CancelHeadcountRequest
{
    public static async Task<Results<NoContent, NotFound>> Handle(Guid id, CrmDbContext db, TimeProvider clock, CancellationToken ct)
    {
        var request = await db.HeadcountRequests.SingleOrDefaultAsync(r => r.Id == id, ct);
        if (request is null)
        {
            return TypedResults.NotFound();
        }

        if (await db.Deployments.AnyAsync(d => d.HeadcountRequestId == id && d.Status == DeploymentStatus.Pending, ct))
        {
            throw new DomainException("Someone hired on this request has not started yet. Cancel their deployment first.");
        }

        request.Cancel();
        var applications = await db.Applications.Where(a => a.HeadcountRequestId == id).ToListAsync(ct);
        foreach (var application in applications.Where(a => a.IsOpen))
        {
            application.Withdraw(Application.RequestCancelled, clock.GetUtcNow());
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
