using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Contracts;

/// <summary>Looks up what a client is billed for a role, across its contracts.</summary>
public static class RateCard
{
    /// <summary>
    /// The client's rate for <paramref name="roleTitle"/> today, from any active contract; role names match ignoring
    /// case. When more than one fits, the newest contract's most recent rate wins, so the choice is the same every time.
    /// </summary>
    public static async Task<RateLine?> CurrentRateAsync(CrmDbContext db, Guid clientId, string roleTitle, DateOnly today, CancellationToken ct)
    {
        var contracts = await db.Contracts.Include(c => c.RateLines).Where(c => c.ClientId == clientId).ToListAsync(ct);
        return CurrentRate(contracts, roleTitle, today);
    }

    public static RateLine? CurrentRate(IEnumerable<Contract> contracts, string roleTitle, DateOnly today) =>
        contracts
            .Where(c => c.StatusOn(today) == ContractStatus.Active)
            .OrderByDescending(c => c.StartDate)
            .SelectMany(c => c.RateLines.OrderByDescending(l => l.EffectiveFrom))
            .FirstOrDefault(l => string.Equals(l.RoleTitle, roleTitle.Trim(), StringComparison.OrdinalIgnoreCase) && l.IsEffectiveOn(today));
}
