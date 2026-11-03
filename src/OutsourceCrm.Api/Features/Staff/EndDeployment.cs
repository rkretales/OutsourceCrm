using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Features.Recruitment;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Staff;

/// <summary>
/// POST /api/deployments/{id}/end: decides an active deployment's last day and why it ends. With
/// <c>requestReplacement</c>, recruitment gets a request for one person to take over the seat.
/// </summary>
internal static class EndDeployment
{
    public sealed record Request(DateOnly EndDate, [property: Required] EndReason? Reason, bool RequestReplacement = false);

    public sealed record Response(Guid ReplacementRequestId);

    public static async Task<Results<NoContent, Ok<Response>, NotFound>> Handle(
        Guid id, Request request, CrmDbContext db, CompanyCalendar calendar, TimeProvider clock, CancellationToken ct)
    {
        var deployment = await db.Deployments.SingleOrDefaultAsync(d => d.Id == id, ct);
        if (deployment is null)
        {
            return TypedResults.NotFound();
        }

        var today = await calendar.TodayAsync(ct);
        // The calendar job runs hourly; act on the deployment as it stands today.
        deployment.CatchUp(today);
        var sent = await db.Timesheets
            .Where(t => t.DeploymentId == id && t.Status != Timesheets.TimesheetStatus.Draft && t.WeekStart > request.EndDate.AddDays(-7))
            .ToListAsync(ct);
        if (sent.Any(t => t.HasHoursAfter(request.EndDate)))
        {
            throw new FieldValidationException("endDate", ["Hours sent to the client fall after this day. Choose a later last day."]);
        }

        deployment.End(request.EndDate, request.Reason!.Value, today);

        HeadcountRequest? replacement = null;
        if (request.RequestReplacement)
        {
            var role = await db.Set<RateLine>().Where(l => l.Id == deployment.RateLineId).Select(l => l.RoleTitle).SingleAsync(ct);
            // The replacement starts the day after; open it on the rate in effect then.
            var rate = await RateCard.CurrentRateAsync(db, deployment.ClientId, role, request.EndDate.AddDays(1), ct);
            replacement = HeadcountRequest.ForReplacement(deployment.ClientId, role, deployment.Id, rate?.Id, clock.GetUtcNow());
            db.HeadcountRequests.Add(replacement);
        }

        await db.SaveChangesAsync(ct);
        return replacement is null ? TypedResults.NoContent() : TypedResults.Ok(new Response(replacement.Id));
    }
}
