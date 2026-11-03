using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure.Auth;

namespace OutsourceCrm.Api.Features.Staff;

/// <summary>Routes for deployments. Slices with rules live in their own files.</summary>
internal static class DeploymentEndpoints
{
    public static void MapDeployments(this RouteGroupBuilder api)
    {
        var deployments = api.MapGroup("/deployments").WithTags("Staff");
        deployments.MapPost("/{id:guid}/cancel", CancelDeployment.Handle).RequirePermission(Permissions.StaffManage);
    }
}
