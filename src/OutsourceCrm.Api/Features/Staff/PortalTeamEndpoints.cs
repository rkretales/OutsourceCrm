using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Staff;

/// <summary>GET /api/portal/team: the client's current people. No cost, and nothing of other clients (the Client filter).</summary>
internal static class PortalTeamEndpoints
{
    public static void MapPortalTeam(this RouteGroupBuilder portal) =>
        portal.MapGet("/team", ListTeam).WithTags("Portal").RequirePermission(Permissions.PortalTeamView);

    public sealed record TeamMember(Guid DeploymentId, string FullName, string RoleTitle, DateOnly StartDate, DateOnly? EndDate, DeploymentStatus Status);

    /// <summary>Unpaged: a client's team is bounded by its seats. Sorted in memory, as EF cannot order by a member of the projected row.</summary>
    private static async Task<IReadOnlyList<TeamMember>> ListTeam(CrmDbContext db, CancellationToken ct) =>
        [.. (await DeploymentViews.WithNames(db.Deployments.Where(Deployment.Current), db).ToListAsync(ct))
            .OrderBy(d => d.StaffName, StringComparer.CurrentCultureIgnoreCase)
            .Select(d => new TeamMember(d.Id, d.StaffName, d.RoleTitle, d.StartDate, d.EndDate, d.Status))];
}
