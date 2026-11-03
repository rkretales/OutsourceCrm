using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Features.Staff;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Timesheets;

/// <summary>POST /api/timesheets: a week of hours for a deployment billed by the hour. One per deployment per week.</summary>
internal static class CreateTimesheet
{
    public sealed record Request(Guid DeploymentId, DateOnly WeekStart, [property: Required] IReadOnlyList<decimal> Hours);

    public sealed record Response(Guid Id);

    public static async Task<Created<Response>> Handle(Request request, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct)
    {
        // The Client filter applies, so a deployment with a client outside the caller's data scope reads as unknown.
        var deployment = await db.Deployments.SingleOrDefaultAsync(d => d.Id == request.DeploymentId, ct)
            ?? throw new FieldValidationException("deploymentId", ["Choose a deployment you can see."]);
        if (deployment.Status == DeploymentStatus.Cancelled)
        {
            throw new FieldValidationException("deploymentId", ["This deployment was cancelled, so it has no hours."]);
        }

        var model = await db.Set<RateLine>().Where(l => l.Id == deployment.RateLineId).Select(l => l.BillingModel).SingleAsync(ct);
        if (model != BillingModel.Hourly)
        {
            throw new FieldValidationException("deploymentId", ["Only deployments billed by the hour need timesheets."]);
        }

        if (await db.Timesheets.AnyAsync(t => t.DeploymentId == deployment.Id && t.WeekStart == request.WeekStart, ct))
        {
            throw new ConflictException("Timesheet already exists", "This deployment already has a timesheet for that week.");
        }

        var today = await calendar.TodayAsync(ct);
        var timesheet = Timesheet.Start(deployment.Id, deployment.ClientId, request.WeekStart, deployment.Period, today);
        timesheet.SetHours(request.Hours, deployment.Period, today);
        db.Timesheets.Add(timesheet);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/timesheets/{timesheet.Id}", new Response(timesheet.Id));
    }
}
