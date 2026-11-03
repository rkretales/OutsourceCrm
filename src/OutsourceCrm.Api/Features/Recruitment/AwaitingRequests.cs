using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Contracts;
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
}
