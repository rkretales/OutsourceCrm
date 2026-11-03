using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Timesheets;

/// <summary>A timesheet with the names people read. The same shape serves recruitment staff and the client portal: it holds no cost.</summary>
public sealed record TimesheetResponse(
    Guid Id, Guid DeploymentId, string StaffName, Guid ClientId, string ClientName, string RoleTitle, DateOnly WeekStart,
    IReadOnlyList<decimal> Hours, decimal TotalHours, bool IsLongWeek, TimesheetStatus Status, DateTimeOffset? SubmittedAt,
    DateTimeOffset? DecidedAt, string? RejectionComment, bool DeemedApproved);

public static class TimesheetViews
{
    private sealed record Row(Timesheet Timesheet, string StaffName, string ClientName, string RoleTitle);

    /// <summary>Loads a page of timesheets with their names. The Client filter applies to every part.</summary>
    public static async Task<Paged<TimesheetResponse>> PageAsync(IQueryable<Timesheet> timesheets, CrmDbContext db, PageRequest page, CancellationToken ct)
    {
        var rows = await WithNames(timesheets, db).ToPagedAsync(page, ct);
        return new Paged<TimesheetResponse>([.. rows.Items.Select(ToResponse)], rows.Page, rows.PageSize, rows.Total);
    }

    public static async Task<TimesheetResponse?> FindAsync(IQueryable<Timesheet> timesheets, CrmDbContext db, CancellationToken ct) =>
        await WithNames(timesheets, db).SingleOrDefaultAsync(ct) is { } row
            ? ToResponse(row)
            : null;

    private static IQueryable<Row> WithNames(IQueryable<Timesheet> timesheets, CrmDbContext db) =>
        from t in timesheets
        join d in db.Deployments on t.DeploymentId equals d.Id
        join s in db.StaffMembers on d.StaffMemberId equals s.Id
        join c in db.Clients on t.ClientId equals c.Id
        join l in db.Set<RateLine>() on d.RateLineId equals l.Id
        select new Row(t, s.FullName, c.Name, l.RoleTitle);

    private static TimesheetResponse ToResponse(Row row)
    {
        var t = row.Timesheet;
        return new TimesheetResponse(
            t.Id, t.DeploymentId, row.StaffName, t.ClientId, row.ClientName, row.RoleTitle, t.WeekStart, t.Hours, t.TotalHours, t.IsLongWeek,
            t.Status, t.SubmittedAt, t.DecidedAt, t.RejectionComment, t.DeemedApproved);
    }
}
