using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Contracts;

/// <summary>
/// Renews auto-renew contracts that have passed their end date, in every company. Each company's
/// "today" is taken in its own time zone, so a contract renews the day after it ends there.
/// </summary>
internal sealed partial class ContractRenewals(CrmDbContext db, TimeProvider clock, ILogger<ContractRenewals> logger) : IHourlyJob
{
    public async Task RunAsync(CancellationToken ct)
    {
        var companies = await db.Companies.Select(c => new { c.Id, c.TimeZoneId }).ToListAsync(ct);
        foreach (var company in companies)
        {
            try
            {
                await RenewAsync(company.Id, company.TimeZoneId, ct);
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                // One company's failure (an edit that raced the job, a bad time zone) must not hold up the others;
                // its contracts are tried again on the next run.
                LogFailed(company.Id, error);
            }
            finally
            {
                db.ChangeTracker.Clear();
            }
        }
    }

    private async Task RenewAsync(Guid companyId, string timeZoneId, CancellationToken ct)
    {
        using var _ = db.CompanyScope.Enter(companyId);
        var today = CompanyCalendar.Today(timeZoneId, clock);
        var due = await db.Contracts.Where(c => c.AutoRenew && c.EndDate < today).ToListAsync(ct);
        foreach (var contract in due)
        {
            contract.RenewIfDue(today);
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
