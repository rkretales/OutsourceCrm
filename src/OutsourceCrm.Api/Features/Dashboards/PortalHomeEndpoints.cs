using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Features.Invoicing;
using OutsourceCrm.Api.Features.Recruitment;
using OutsourceCrm.Api.Features.Requests;
using OutsourceCrm.Api.Features.Staff;
using OutsourceCrm.Api.Features.Timesheets;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Dashboards;

/// <summary>GET /api/portal/home: what needs the client's attention. Figures for areas the user cannot open are null.</summary>
internal static class PortalHomeEndpoints
{
    // Open to every portal user: each figure is checked against its own permission, and left null without it.
    public static void MapPortalHome(this RouteGroupBuilder portal) => portal.MapGet("/home", Home).WithTags("Portal");

    public sealed record PortalHome(
        int? Team, int? StartingSoon, int? TimesheetsToApprove, int? OpenRequests, int? WaitingOnYou, int? CandidatesToReview, decimal? InvoicesDue,
        decimal? InvoicesOverdue);

    private static async Task<PortalHome> Home(CrmDbContext db, UserAccess access, CompanyCalendar calendar, CancellationToken ct)
    {
        var can = await access.GetAsync(ct);
        var today = await calendar.TodayAsync(ct);
        int? team = null, starting = null, timesheets = null, open = null, waiting = null, candidates = null;
        decimal? due = null, overdue = null;

        if (can.Has(Permissions.PortalTeamView))
        {
            team = await db.Deployments.CountAsync(Deployment.Current, ct);
            starting = await db.Deployments.CountAsync(d => d.Status == DeploymentStatus.Pending, ct);
        }

        if (can.Has(Permissions.PortalTimesheetsApprove))
        {
            timesheets = await db.Timesheets.CountAsync(t => t.Status == TimesheetStatus.Submitted, ct);
        }

        if (can.Has(Permissions.PortalRequestsManage))
        {
            open = await db.Requests.CountAsync(ClientRequest.IsOpen, ct);
            waiting = await db.Requests.CountAsync(r => r.Status == RequestStatus.WaitingOnClient, ct);
        }

        if (can.Has(Permissions.PortalHeadcountRequest))
        {
            candidates = await db.Applications.CountAsync(a =>
                (a.Stage == ApplicationStage.SubmittedToClient || a.Stage == ApplicationStage.ClientInterview) && a.ClientApprovedAt == null, ct);
        }

        if (can.Has(Permissions.PortalInvoicesView))
        {
            var unpaid = await db.Invoices.Where(i => i.Status == InvoiceStatus.Issued).Select(i => new { i.Total, i.DueOn }).ToListAsync(ct);
            due = unpaid.Sum(i => i.Total);
            overdue = unpaid.Where(i => i.DueOn < today).Sum(i => i.Total);
        }

        return new PortalHome(team, starting, timesheets, open, waiting, candidates, due, overdue);
    }
}
