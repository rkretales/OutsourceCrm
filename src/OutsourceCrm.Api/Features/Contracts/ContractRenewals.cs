using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Pipeline;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Contracts;

/// <summary>
/// Renews auto-renew contracts that have passed their end date, in every company, and closes their open renewal
/// deals as won. Each company's "today" is taken in its own time zone, so a contract renews the day after it ends there.
/// </summary>
internal sealed partial class ContractRenewals(CrmDbContext db, TimeProvider clock, ILogger<ContractRenewals> logger) : IHourlyJob
{
    public Task RunAsync(CancellationToken ct) => db.ForEachCompanyAsync((id, zone) => RenewAsync(id, zone, ct), LogFailed, ct);

    private async Task RenewAsync(Guid companyId, string timeZoneId, CancellationToken ct)
    {
        var today = CompanyCalendar.Today(timeZoneId, clock);
        var due = await db.Contracts.Where(c => c.AutoRenew && c.EndDate < today).ToListAsync(ct);
        foreach (var contract in due)
        {
            contract.RenewIfDue(today);
        }

        // The renewal happened, so the open renewal deals for the old end dates are won and leave the forecast.
        var renewedIds = due.Select(c => c.Id).ToList();
        var renewalDeals = await db.Deals
            .Where(d => d.Kind == DealKind.Renewal && d.ContractId != null && renewedIds.Contains(d.ContractId.Value))
            .Where(Deal.OpenFilter)
            .ToListAsync(ct);
        foreach (var deal in renewalDeals)
        {
            deal.CloseAsRenewed(today);
        }

        // Each contract carries a version, so a contract a user changed since it was loaded is not overwritten.
        await db.SaveChangesAsync(ct);
        if (due.Count > 0)
        {
            LogRenewed(due.Count, companyId);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Renewed {Count} contracts in company {CompanyId}")]
    private partial void LogRenewed(int count, Guid companyId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Renewing contracts failed for company {CompanyId}")]
    private partial void LogFailed(Guid companyId, Exception error);
}
