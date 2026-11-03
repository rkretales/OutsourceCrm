using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Staff;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Pipeline;

/// <summary>
/// Opens a renewal deal 90 days before a contract ends, for every contract in every company that has none for
/// its current end date. A renewed contract gets a new end date, and so a new renewal deal next time round.
/// </summary>
internal sealed partial class RenewalDeals(CrmDbContext db, TimeProvider clock, ILogger<RenewalDeals> logger) : IHourlyJob
{
    public const int DaysAhead = 90;

    public Task RunAsync(CancellationToken ct) => db.ForEachCompanyAsync((id, zone) => OpenDealsAsync(id, zone, ct), LogFailed, ct);

    private async Task OpenDealsAsync(Guid companyId, string timeZoneId, CancellationToken ct)
    {
        var today = CompanyCalendar.Today(timeZoneId, clock);
        var last = today.AddDays(DaysAhead);
        var contracts = await db.Contracts
            .Include(c => c.RateLines)
            .Where(c => c.EndDate >= today && c.EndDate <= last)
            .Where(c => !db.Deals.Any(d => d.Kind == DealKind.Renewal && d.ContractId == c.Id && d.RenewsEndDate == c.EndDate))
            .ToListAsync(ct);
        if (contracts.Count == 0)
        {
            return;
        }

        var clientIds = contracts.Select(c => c.ClientId).Distinct().ToList();
        var managers = await db.Clients.Where(c => clientIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.AccountManagerId, ct);
        var lineIds = contracts.SelectMany(c => c.RateLines).Select(l => l.Id).ToList();
        var seats = await db.Deployments
            .Where(Deployment.Current)
            .Where(d => lineIds.Contains(d.RateLineId))
            .GroupBy(d => d.RateLineId)
            .Select(g => new { RateLineId = g.Key, Seats = g.Count() })
            .ToDictionaryAsync(g => g.RateLineId, g => g.Seats, ct);
        foreach (var contract in contracts)
        {
            db.Deals.Add(Deal.OpenRenewal(contract, managers[contract.ClientId], today, seats));
        }

        await db.SaveChangesAsync(ct);
        LogOpened(contracts.Count, companyId);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Opened {Count} renewal deals in company {CompanyId}")]
    private partial void LogOpened(int count, Guid companyId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Opening renewal deals failed for company {CompanyId}")]
    private partial void LogFailed(Guid companyId, Exception error);
}
