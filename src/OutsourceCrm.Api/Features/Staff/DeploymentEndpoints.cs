using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Staff;

/// <summary>Routes for deployments. Slices with rules live in their own files.</summary>
internal static class DeploymentEndpoints
{
    public static void MapDeployments(this RouteGroupBuilder api)
    {
        var deployments = api.MapGroup("/deployments").WithTags("Staff");
        deployments.MapGet("/", ListDeployments).RequirePermission(Permissions.StaffView);
        deployments.MapPost("/", DeployFromBench.Handle).RequirePermission(Permissions.StaffManage);
        deployments.MapPost("/{id:guid}/end", EndDeployment.Handle).RequirePermission(Permissions.StaffManage);
        deployments.MapPost("/{id:guid}/cancel", CancelDeployment.Handle).RequirePermission(Permissions.StaffManage);
    }

    /// <summary>Newest first. <paramref name="current"/> keeps only pending and active deployments: who is placed now.</summary>
    private static async Task<Paged<DeploymentResponse>> ListDeployments(
        [AsParameters] PageRequest page, DeploymentStatus? status, bool? current, Guid? clientId, Guid? staffMemberId, CrmDbContext db,
        CancellationToken ct)
    {
        var deployments = db.Deployments.AsQueryable();
        if (status is { } wantedStatus)
        {
            deployments = deployments.Where(d => d.Status == wantedStatus);
        }

        if (current == true)
        {
            deployments = deployments.Where(Deployment.Current);
        }

        if (clientId is { } wantedClient)
        {
            deployments = deployments.Where(d => d.ClientId == wantedClient);
        }

        if (staffMemberId is { } wantedStaff)
        {
            deployments = deployments.Where(d => d.StaffMemberId == wantedStaff);
        }

        return await DeploymentViews.WithNames(deployments.OrderByDescending(d => d.StartDate).ThenBy(d => d.Id), db).ToPagedAsync(page, ct);
    }
}
