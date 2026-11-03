using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Staff;

/// <summary>
/// POST /api/deployments/{id}/cancel, for a deployment that has not started. When it came from a hire, the hire was a
/// no-show: the application is withdrawn with that reason and the request's position opens again.
/// </summary>
internal static class CancelDeployment
{
    public static async Task<Results<NoContent, NotFound>> Handle(
        Guid id, CrmDbContext db, CompanyCalendar calendar, TimeProvider clock, CancellationToken ct)
    {
        var deployment = await db.Deployments.SingleOrDefaultAsync(d => d.Id == id, ct);
        if (deployment is null)
        {
            return TypedResults.NotFound();
        }

        var today = await calendar.TodayAsync(ct);
        // The calendar job runs hourly; act on the deployment as it stands today.
        deployment.CatchUp(today);
        deployment.Cancel(today);
        if (await db.Timesheets.AnyAsync(t => t.DeploymentId == id && t.Status != Timesheets.TimesheetStatus.Draft, ct))
        {
            throw new DomainException("Hours have been sent to the client for this deployment, so it started. End it instead.");
        }

        if (deployment.ApplicationId is { } applicationId)
        {
            var application = await db.Applications.SingleAsync(a => a.Id == applicationId, ct);
            application.MarkNoShow(clock.GetUtcNow());
            var request = await db.HeadcountRequests.SingleAsync(r => r.Id == application.HeadcountRequestId, ct);
            request.RecordNoShow();
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
