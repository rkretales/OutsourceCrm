using Microsoft.AspNetCore.Http.HttpResults;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Timesheets;

/// <summary>Routes for timesheets. Slices with rules live in their own files.</summary>
internal static class TimesheetEndpoints
{
    public static void MapTimesheets(this RouteGroupBuilder api)
    {
        var timesheets = api.MapGroup("/timesheets").WithTags("Timesheets");
        timesheets.MapGet("/", ListTimesheets).RequirePermission(Permissions.TimesheetsView);
        timesheets.MapGet("/{id:guid}", GetTimesheet).RequirePermission(Permissions.TimesheetsView);
        timesheets.MapPost("/", CreateTimesheet.Handle).RequirePermission(Permissions.TimesheetsManage);
        timesheets.MapPut("/{id:guid}", ChangeTimesheet.Handle).RequirePermission(Permissions.TimesheetsManage);
        timesheets.MapPost("/{id:guid}/submit", SubmitTimesheet.Handle).RequirePermission(Permissions.TimesheetsManage);
    }

    /// <summary>Newest week first.</summary>
    private static Task<Paged<TimesheetResponse>> ListTimesheets(
        [AsParameters] PageRequest page, TimesheetStatus? status, Guid? deploymentId, Guid? clientId, DateOnly? weekStart, CrmDbContext db,
        CancellationToken ct)
    {
        var timesheets = db.Timesheets.AsQueryable();
        if (status is { } wantedStatus)
        {
            timesheets = timesheets.Where(t => t.Status == wantedStatus);
        }

        if (deploymentId is { } wantedDeployment)
        {
            timesheets = timesheets.Where(t => t.DeploymentId == wantedDeployment);
        }

        if (clientId is { } wantedClient)
        {
            timesheets = timesheets.Where(t => t.ClientId == wantedClient);
        }

        if (weekStart is { } wantedWeek)
        {
            timesheets = timesheets.Where(t => t.WeekStart == wantedWeek);
        }

        return TimesheetViews.PageAsync(timesheets.OrderByDescending(t => t.WeekStart).ThenBy(t => t.Id), db, page, ct);
    }

    private static async Task<Results<Ok<TimesheetResponse>, NotFound>> GetTimesheet(Guid id, CrmDbContext db, CancellationToken ct) =>
        await TimesheetViews.FindAsync(db.Timesheets.Where(t => t.Id == id), db, ct) is { } timesheet
            ? TypedResults.Ok(timesheet)
            : TypedResults.NotFound();
}
