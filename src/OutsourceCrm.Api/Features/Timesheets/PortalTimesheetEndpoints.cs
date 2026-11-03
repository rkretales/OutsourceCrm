using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Timesheets;

/// <summary>
/// The client's side of timesheets: weeks sent to them, to approve or reject. Drafts are the company's own business
/// and read as not found; the Client filter keeps everything to the signed-in user's client.
/// </summary>
internal static class PortalTimesheetEndpoints
{
    public static void MapPortalTimesheets(this RouteGroupBuilder portal)
    {
        var timesheets = portal.MapGroup("/timesheets").WithTags("Portal").RequirePermission(Permissions.PortalTimesheetsApprove);
        timesheets.MapGet("/", ListSent);
        timesheets.MapPost("/{id:guid}/approve", Approve);
        timesheets.MapPost("/{id:guid}/reject", Reject);
    }

    public sealed record RejectRequest([property: MaxLength(500)] string Comment);

    /// <summary>Waiting for a decision first, then the most recent weeks.</summary>
    private static Task<Paged<TimesheetResponse>> ListSent([AsParameters] PageRequest page, CrmDbContext db, CancellationToken ct) =>
        TimesheetViews.PageAsync(
            db.Timesheets.Where(t => t.Status != TimesheetStatus.Draft)
                .OrderBy(t => t.Status == TimesheetStatus.Submitted ? 0 : 1).ThenByDescending(t => t.WeekStart).ThenBy(t => t.Id),
            db, page, ct);

    private static Task<Results<NoContent, NotFound>> Approve(Guid id, CrmDbContext db, TimeProvider clock, CancellationToken ct) =>
        DecideAsync(id, db, t => t.Approve(clock.GetUtcNow()), ct);

    private static Task<Results<NoContent, NotFound>> Reject(Guid id, RejectRequest request, CrmDbContext db, TimeProvider clock, CancellationToken ct) =>
        DecideAsync(id, db, t => t.Reject(request.Comment, clock.GetUtcNow()), ct);

    private static async Task<Results<NoContent, NotFound>> DecideAsync(Guid id, CrmDbContext db, Action<Timesheet> decide, CancellationToken ct)
    {
        var timesheet = await db.Timesheets.Where(t => t.Status != TimesheetStatus.Draft).SingleOrDefaultAsync(t => t.Id == id, ct);
        if (timesheet is null)
        {
            return TypedResults.NotFound();
        }

        decide(timesheet);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
