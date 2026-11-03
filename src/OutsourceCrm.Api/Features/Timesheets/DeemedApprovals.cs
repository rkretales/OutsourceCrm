using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Timesheets;

/// <summary>
/// Approves timesheets a client has left submitted for longer than the company's deemed-approval period
/// (<c>DeemedApprovalDays</c>, 7 by default), and records them as deemed approved.
/// </summary>
internal sealed partial class DeemedApprovals(CrmDbContext db, TimeProvider clock, ILogger<DeemedApprovals> logger) : IHourlyJob
{
    public Task RunAsync(CancellationToken ct) => db.ForEachCompanyAsync((id, _) => ApproveAsync(id, ct), LogFailed, ct);

    private async Task ApproveAsync(Guid companyId, CancellationToken ct)
    {
        var days = await db.Companies.Where(c => c.Id == companyId).Select(c => c.DeemedApprovalDays).SingleAsync(ct);
        var now = clock.GetUtcNow();
        var cutoff = now.AddDays(-days);
        var due = await db.Timesheets.Where(t => t.Status == TimesheetStatus.Submitted && t.SubmittedAt <= cutoff).ToListAsync(ct);
        foreach (var timesheet in due)
        {
            timesheet.DeemApproveIfDue(now, days);
        }

        await db.SaveChangesAsync(ct);
        if (due.Count > 0)
        {
            LogApproved(due.Count, companyId);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Deemed {Count} timesheets approved in company {CompanyId}")]
    private partial void LogApproved(int count, Guid companyId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Deemed approval failed for company {CompanyId}")]
    private partial void LogFailed(Guid companyId, Exception error);
}
