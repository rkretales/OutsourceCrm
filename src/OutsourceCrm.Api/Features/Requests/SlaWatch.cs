using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Requests;

/// <summary>
/// Records SLA breaches the first time it sees them, and closes requests resolved seven days ago. Breach times are the
/// moments the targets were passed, worked out from the history, not the moment the job noticed.
/// </summary>
internal sealed partial class SlaWatch(CrmDbContext db, TimeProvider clock, ILogger<SlaWatch> logger) : IHourlyJob
{
    public Task RunAsync(CancellationToken ct) => db.ForEachCompanyAsync((id, _) => WatchAsync(id, ct), LogFailed, ct);

    private async Task WatchAsync(Guid companyId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var requests = await db.Requests.Include(r => r.History)
            .Where(r => r.Status != RequestStatus.Closed)
            .ToListAsync(ct);
        var overrides = await SlaPolicy.OverridesAsync(db, [.. requests.Select(r => r.ClientId).Distinct()], now, ct);
        var changed = 0;
        foreach (var request in requests)
        {
            var (first, resolution) = SlaPolicy.Read(request, overrides.GetValueOrDefault(request.ClientId, []), now);
            var recorded = request.RecordBreaches(
                first.State is SlaState.Breached or SlaState.Missed ? first.BreachedAt : null,
                resolution.State is SlaState.Breached or SlaState.Missed ? resolution.BreachedAt : null);
            if (recorded | request.AutoCloseIfDue(now))
            {
                changed++;
            }
        }

        await db.SaveChangesAsync(ct);
        if (changed > 0)
        {
            LogChanged(changed, companyId);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Recorded breaches or closed {Count} requests in company {CompanyId}")]
    private partial void LogChanged(int count, Guid companyId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Watching SLAs failed for company {CompanyId}")]
    private partial void LogFailed(Guid companyId, Exception error);
}
