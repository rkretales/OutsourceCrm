using Microsoft.EntityFrameworkCore;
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

    public async Task RunAsync(CancellationToken ct)
    {
        var companies = await db.Companies.Select(c => new { c.Id, c.TimeZoneId }).ToListAsync(ct);
        foreach (var company in companies)
        {
            try
            {
                await OpenDealsAsync(company.Id, company.TimeZoneId, ct);
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                LogFailed(company.Id, error);
            }
            finally
            {
                db.ChangeTracker.Clear();
            }
        }
    }

    private async Task OpenDealsAsync(Guid companyId, string timeZoneId, CancellationToken ct)
    {
        using var _ = db.CompanyScope.Enter(companyId);
        var today = CompanyCalendar.Today(timeZoneId, clock);
        var last = today.AddDays(DaysAhead);
        var contracts = await db.Contracts
            .Include(c => c.RateLines)
            .Where(c => c.EndDate >= today && c.EndDate <= last)
            .Where(c => !db.Deals.Any(d => d.Kind == DealKind.Renewal && d.ContractId == c.Id && d.ExpectedCloseDate == c.EndDate))
            .ToListAsync(ct);
        if (contracts.Count == 0)
        {
            return;
        }

        var clientIds = contracts.Select(c => c.ClientId).Distinct().ToList();
        var managers = await db.Clients.Where(c => clientIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.AccountManagerId, ct);
        foreach (var contract in contracts)
        {
            db.Deals.Add(Deal.OpenRenewal(contract, managers[contract.ClientId], today));
        }

        await db.SaveChangesAsync(ct);
        LogOpened(contracts.Count, companyId);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Opened {Count} renewal deals in company {CompanyId}")]
    private partial void LogOpened(int count, Guid companyId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Opening renewal deals failed for company {CompanyId}")]
    private partial void LogFailed(Guid companyId, Exception error);
}
