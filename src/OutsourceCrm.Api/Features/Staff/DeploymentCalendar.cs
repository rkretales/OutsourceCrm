using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Staff;

/// <summary>
/// Keeps deployments in step with the calendar, in every company: Pending becomes Active on the start date, and
/// Active becomes Ended the day after a decided end date.
/// </summary>
internal sealed partial class DeploymentCalendar(CrmDbContext db, TimeProvider clock, ILogger<DeploymentCalendar> logger) : IHourlyJob
{
    public Task RunAsync(CancellationToken ct) => db.ForEachCompanyAsync((_, zone) => CatchUpAsync(CompanyCalendar.Today(zone, clock), ct), LogFailed, ct);

    private async Task CatchUpAsync(DateOnly today, CancellationToken ct)
    {
        var due = await db.Deployments
            .Where(d => (d.Status == DeploymentStatus.Pending && d.StartDate <= today)
                || (d.Status == DeploymentStatus.Active && d.EndDate != null && d.EndDate < today))
            .ToListAsync(ct);
        foreach (var deployment in due)
        {
            deployment.CatchUp(today);
        }

        await db.SaveChangesAsync(ct);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Updating deployments failed for company {CompanyId}")]
    private partial void LogFailed(Guid companyId, Exception error);
}
