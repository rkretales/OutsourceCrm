using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Timesheets;

/// <summary>PUT /api/timesheets/{id}: replaces the week's hours. A rejected timesheet goes back to Draft for the correction.</summary>
internal static class ChangeTimesheet
{
    public sealed record Request([property: Required] IReadOnlyList<decimal> Hours);

    public static async Task<Results<NoContent, NotFound>> Handle(Guid id, Request request, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct)
    {
        var timesheet = await db.Timesheets.SingleOrDefaultAsync(t => t.Id == id, ct);
        if (timesheet is null)
        {
            return TypedResults.NotFound();
        }

        var deployment = await db.Deployments.SingleAsync(d => d.Id == timesheet.DeploymentId, ct);
        if (timesheet.Status == TimesheetStatus.Rejected)
        {
            timesheet.Reopen();
        }

        timesheet.SetHours(request.Hours, deployment.Period, await calendar.TodayAsync(ct));
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
