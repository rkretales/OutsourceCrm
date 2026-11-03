using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Staff;

/// <summary>Rules for putting a staff member with a client, shared by hiring and deploying from the bench.</summary>
public static class Placement
{
    /// <summary>A staff member has at most one pending or active deployment, with any client.</summary>
    public static async Task EnsureFreeAsync(CrmDbContext db, StaffMember staff, CancellationToken ct)
    {
        // Placements with clients outside the caller's data scope count too.
        if (await db.Deployments.IgnoreQueryFilters([CrmDbContext.ClientFilter]).Where(Deployment.Current).AnyAsync(d => d.StaffMemberId == staff.Id, ct))
        {
            throw new DomainException($"{staff.FullName} is already placed. End that deployment before placing them again.");
        }
    }
}
