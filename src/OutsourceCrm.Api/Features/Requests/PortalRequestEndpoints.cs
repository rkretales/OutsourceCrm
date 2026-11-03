using Microsoft.AspNetCore.Http.HttpResults;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Requests;

/// <summary>The client's requests: raising them, following them and replying. Internal notes never appear here.</summary>
internal static class PortalRequestEndpoints
{
    public static void MapPortalRequests(this RouteGroupBuilder portal)
    {
        var requests = portal.MapGroup("/requests").WithTags("Portal").RequirePermission(Permissions.PortalRequestsManage);
        requests.MapGet("/", ListRequests);
        requests.MapGet("/{id:guid}", GetRequest);
        requests.MapPost("/", RaiseRequest.HandlePortal);
        requests.MapPost("/{id:guid}/messages", PostMessage.HandlePortal);
    }

    private static Task<Paged<RequestListItem>> ListRequests([AsParameters] PageRequest page, CrmDbContext db, TimeProvider clock, CancellationToken ct) =>
        RequestViews.PageAsync(RequestEndpoints.Ordered(db.Requests), db, page, clock.GetUtcNow(), RequestAudience.Client, ct);

    private static async Task<Results<Ok<RequestDetail>, NotFound>> GetRequest(Guid id, CrmDbContext db, TimeProvider clock, CancellationToken ct) =>
        await RequestViews.FindAsync(db.Requests.Where(r => r.Id == id), db, clock.GetUtcNow(), RequestAudience.Client, ct) is { } request
            ? TypedResults.Ok(request)
            : TypedResults.NotFound();
}
