using Microsoft.AspNetCore.Http.HttpResults;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Requests;

/// <summary>Routes for client requests. Slices with rules live in their own files.</summary>
internal static class RequestEndpoints
{
    public static void MapRequests(this RouteGroupBuilder api)
    {
        var requests = api.MapGroup("/requests").WithTags("Requests");
        requests.MapGet("/", ListRequests).RequirePermission(Permissions.RequestsView);
        requests.MapGet("/{id:guid}", GetRequest).RequirePermission(Permissions.RequestsView);
        requests.MapPost("/", RaiseRequest.Handle).RequirePermission(Permissions.RequestsManage);
        requests.MapPatch("/{id:guid}", ChangeRequest.Handle).RequirePermission(Permissions.RequestsManage);
        requests.MapPost("/{id:guid}/messages", PostMessage.Handle).RequirePermission(Permissions.RequestsManage);
        requests.MapPost("/{id:guid}/status", ChangeRequestStatus.Handle).RequirePermission(Permissions.RequestsManage);
    }

    /// <summary>
    /// Unfinished requests first, highest priority first, oldest first within a priority. <paramref name="open"/> keeps only
    /// unfinished ones (not resolved or closed).
    /// </summary>
    private static Task<Paged<RequestListItem>> ListRequests(
        [AsParameters] PageRequest page, RequestStatus? status, RequestPriority? priority, Guid? clientId, bool? open, CrmDbContext db,
        TimeProvider clock, CancellationToken ct)
    {
        var requests = db.Requests.AsQueryable();
        if (status is { } wantedStatus)
        {
            requests = requests.Where(r => r.Status == wantedStatus);
        }

        if (priority is { } wantedPriority)
        {
            requests = requests.Where(r => r.Priority == wantedPriority);
        }

        if (clientId is { } wantedClient)
        {
            requests = requests.Where(r => r.ClientId == wantedClient);
        }

        if (open == true)
        {
            requests = requests.Where(r => r.Status != RequestStatus.Resolved && r.Status != RequestStatus.Closed);
        }

        return RequestViews.PageAsync(Ordered(requests), db, page, clock.GetUtcNow(), ct);
    }

    internal static IOrderedQueryable<ClientRequest> Ordered(IQueryable<ClientRequest> requests) =>
        requests
            .OrderBy(r => r.Status == RequestStatus.Resolved || r.Status == RequestStatus.Closed ? 1 : 0)
            .ThenBy(r => r.Priority)
            .ThenBy(r => r.CreatedAt)
            .ThenBy(r => r.Id);

    private static async Task<Results<Ok<RequestDetail>, NotFound>> GetRequest(Guid id, CrmDbContext db, TimeProvider clock, CancellationToken ct) =>
        await RequestViews.FindAsync(db.Requests.Where(r => r.Id == id), db, clock.GetUtcNow(), includeInternalNotes: true, ct) is { } request
            ? TypedResults.Ok(request)
            : TypedResults.NotFound();
}
