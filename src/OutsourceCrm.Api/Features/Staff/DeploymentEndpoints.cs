using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Staff;

/// <summary>Routes for deployments, and the client portal's view of its team. Slices with rules live in their own files.</summary>
internal static class DeploymentEndpoints
{
    public static void MapDeployments(this RouteGroupBuilder api)
    {
        var deployments = api.MapGroup("/deployments").WithTags("Staff");
        deployments.MapGet("/", ListDeployments).RequirePermission(Permissions.StaffView);
        deployments.MapPost("/{id:guid}/end", EndDeployment.Handle).RequirePermission(Permissions.StaffManage);
        deployments.MapPost("/{id:guid}/cancel", CancelDeployment.Handle).RequirePermission(Permissions.StaffManage);
    }

    /// <summary>GET /api/portal/team: the client's current people. No cost, and nothing of other clients (the Client filter).</summary>
    public static void MapPortalTeam(this RouteGroupBuilder portal) =>
        portal.MapGet("/team", ListTeam).WithTags("Portal").RequirePermission(Permissions.PortalTeamView);

    public sealed record DeploymentResponse(
        Guid Id, Guid StaffMemberId, string StaffName, Guid ClientId, string ClientName, string RoleTitle, DateOnly StartDate, DateOnly? EndDate,
        DeploymentStatus Status, EndReason? EndReason);

    public sealed record TeamMember(Guid DeploymentId, string FullName, string RoleTitle, DateOnly StartDate, DateOnly? EndDate, DeploymentStatus Status);

    internal sealed record DeploymentRow(
        Guid Id, Guid StaffMemberId, string StaffName, Guid ClientId, string ClientName, string RoleTitle, DateOnly StartDate, DateOnly? EndDate,
        DeploymentStatus Status, EndReason? EndReason);

    private static async Task<Paged<DeploymentResponse>> ListDeployments(
        [AsParameters] PageRequest page, DeploymentStatus? status, Guid? clientId, Guid? staffMemberId, CrmDbContext db, CancellationToken ct)
    {
        var deployments = db.Deployments.AsQueryable();
        if (status is { } wantedStatus)
        {
            deployments = deployments.Where(d => d.Status == wantedStatus);
        }

        if (clientId is { } wantedClient)
        {
            deployments = deployments.Where(d => d.ClientId == wantedClient);
        }

        if (staffMemberId is { } wantedStaff)
        {
            deployments = deployments.Where(d => d.StaffMemberId == wantedStaff);
        }

        return await WithNames(deployments.OrderByDescending(d => d.StartDate).ThenBy(d => d.Id), db)
            .Select(d => new DeploymentResponse(
                d.Id, d.StaffMemberId, d.StaffName, d.ClientId, d.ClientName, d.RoleTitle, d.StartDate, d.EndDate, d.Status, d.EndReason))
            .ToPagedAsync(page, ct);
    }

    /// <summary>Unpaged: a client's team is bounded by its seats.</summary>
    private static async Task<IReadOnlyList<TeamMember>> ListTeam(CrmDbContext db, CancellationToken ct) =>
        // Sorted in memory: EF cannot order by a member of the projected row.
        [.. (await WithNames(db.Deployments.Where(Deployment.Current), db).ToListAsync(ct))
            .OrderBy(d => d.StaffName, StringComparer.CurrentCultureIgnoreCase)
            .Select(d => new TeamMember(d.Id, d.StaffName, d.RoleTitle, d.StartDate, d.EndDate, d.Status))];

    internal static IQueryable<DeploymentRow> WithNames(IQueryable<Deployment> deployments, CrmDbContext db) =>
        from d in deployments
        join s in db.StaffMembers on d.StaffMemberId equals s.Id
        join c in db.Clients on d.ClientId equals c.Id
        join l in db.Set<OutsourceCrm.Api.Features.Contracts.RateLine>() on d.RateLineId equals l.Id
        select new DeploymentRow(d.Id, d.StaffMemberId, s.FullName, d.ClientId, c.Name, l.RoleTitle, d.StartDate, d.EndDate, d.Status, d.EndReason);
}
