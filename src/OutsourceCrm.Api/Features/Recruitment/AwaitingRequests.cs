using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

/// <summary>Opens requests that were waiting for a contract, once the client's rate card covers their role.</summary>
public static class AwaitingRequests
{
    /// <summary>
    /// Call after changing <paramref name="contract"/>'s rate card and before saving, so the new rate and the
    /// requests it opens are saved together.
    /// </summary>
    public static async Task OpenCoveredAsync(CrmDbContext db, Contract contract, DateOnly today, CancellationToken ct)
    {
        var awaiting = await db.HeadcountRequests
            .Where(r => r.ClientId == contract.ClientId && r.Status == HeadcountRequestStatus.AwaitingContract)
            .ToListAsync(ct);
        foreach (var request in awaiting)
        {
            if (RateCard.CurrentRate([contract], request.RoleTitle, today) is { } rate)
            {
                request.AttachRate(rate.Id);
            }
        }
    }

    /// <summary>Opens every awaiting request whose role the client's rate card now covers, as of <paramref name="today"/>.</summary>
    public static async Task OpenAllCoveredAsync(CrmDbContext db, DateOnly today, CancellationToken ct)
    {
        var awaiting = await db.HeadcountRequests.Where(r => r.Status == HeadcountRequestStatus.AwaitingContract).ToListAsync(ct);
        foreach (var request in awaiting)
        {
            if (await RateCard.CurrentRateAsync(db, request.ClientId, request.RoleTitle, today, ct) is { } rate)
            {
                request.AttachRate(rate.Id);
            }
        }
    }
}

/// <summary>
/// A contract or rate that starts in the future opens nothing when it is added, so this job opens waiting requests
/// on the day their rate starts.
/// </summary>
internal sealed partial class OpenAwaitingRequests(CrmDbContext db, TimeProvider clock, ILogger<OpenAwaitingRequests> logger) : IHourlyJob
{
    public Task RunAsync(CancellationToken ct) => db.ForEachCompanyAsync(async (_, zone) =>
    {
        await AwaitingRequests.OpenAllCoveredAsync(db, CompanyCalendar.Today(zone, clock), ct);
        await db.SaveChangesAsync(ct);
    }, LogFailed, ct);

    [LoggerMessage(Level = LogLevel.Error, Message = "Opening awaiting requests failed for company {CompanyId}")]
    private partial void LogFailed(Guid companyId, Exception error);
}
