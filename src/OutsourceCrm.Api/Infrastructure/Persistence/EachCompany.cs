using Microsoft.EntityFrameworkCore;

namespace OutsourceCrm.Api.Infrastructure.Persistence;

public static class EachCompany
{
    /// <summary>
    /// Runs <paramref name="work"/> once per company, inside that company's scope and with its time zone. One
    /// company's failure (an edit that raced the job, a bad time zone) is reported and does not hold up the
    /// others; a job simply tries that company again on its next run.
    /// </summary>
    public static async Task ForEachCompanyAsync(
        this CrmDbContext db, Func<Guid, string, Task> work, Action<Guid, Exception> onFailure, CancellationToken ct)
    {
        var companies = await db.Companies.Select(c => new { c.Id, c.TimeZoneId }).ToListAsync(ct);
        foreach (var company in companies)
        {
            try
            {
                using var _ = db.CompanyScope.Enter(company.Id);
                await work(company.Id, company.TimeZoneId);
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                onFailure(company.Id, error);
            }
            finally
            {
                // Nothing a failed company left half-done is saved with the next one.
                db.ChangeTracker.Clear();
            }
        }
    }
}
