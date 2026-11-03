using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Features.Recruitment;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Staff;

/// <summary>Routes for deployments. Module 6 adds the rest; a hire's no-show needs cancelling now.</summary>
internal static class DeploymentEndpoints
{
    public static void MapDeployments(this RouteGroupBuilder api)
    {
        var deployments = api.MapGroup("/deployments").WithTags("Staff");
        deployments.MapPost("/{id:guid}/cancel", CancelDeployment).RequirePermission(Permissions.StaffManage);
    }

    /// <summary>
    /// POST /api/deployments/{id}/cancel. When the deployment came from a hire, the hire was a no-show: the application
    /// is withdrawn with that reason and the request's position opens again.
    /// </summary>
    private static async Task<Results<NoContent, NotFound>> CancelDeployment(Guid id, CrmDbContext db, TimeProvider clock, CancellationToken ct)
    {
        var deployment = await db.Deployments.SingleOrDefaultAsync(d => d.Id == id, ct);
        if (deployment is null)
        {
            return TypedResults.NotFound();
        }

        deployment.Cancel();
        if (deployment.ApplicationId is { } applicationId)
        {
            var application = await db.Applications.SingleAsync(a => a.Id == applicationId, ct);
            application.MarkNoShow(clock.GetUtcNow());
            var request = await db.HeadcountRequests.SingleAsync(r => r.Id == application.HeadcountRequestId, ct);
            request.RecordNoShow();
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
