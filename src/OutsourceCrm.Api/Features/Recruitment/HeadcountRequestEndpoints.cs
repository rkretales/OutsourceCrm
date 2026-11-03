using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

/// <summary>Routes for headcount requests, for recruitment and for the client portal. Slices with rules live in their own files.</summary>
internal static class HeadcountRequestEndpoints
{
    public static void MapHeadcountRequests(this RouteGroupBuilder api)
    {
        var requests = api.MapGroup("/headcount-requests").WithTags("Recruitment");
        requests.MapGet("/", ListRequests).RequirePermission(Permissions.RecruitmentView);
        requests.MapGet("/{id:guid}", GetRequest).RequirePermission(Permissions.RecruitmentView);
        requests.MapPost("/", RaiseHeadcountRequest.Handle).RequirePermission(Permissions.RecruitmentManage);
        requests.MapPost("/{id:guid}/cancel", CancelHeadcountRequest.Handle).RequirePermission(Permissions.RecruitmentManage);
    }

    /// <summary>The portal's view: the Client filter limits it to the signed-in user's own client.</summary>
    public static void MapPortalHeadcountRequests(this RouteGroupBuilder portal)
    {
        var requests = portal.MapGroup("/headcount-requests").WithTags("Portal").RequirePermission(Permissions.PortalHeadcountRequest);
        requests.MapGet("/", ListRequests);
        requests.MapPost("/", RaiseHeadcountRequest.HandlePortal);
    }

    public sealed record HeadcountRequestResponse(
        Guid Id, Guid ClientId, string ClientName, string RoleTitle, int Positions, int Hires, HeadcountRequestStatus Status,
        Guid? RateLineId, Guid? DealId, Guid? ReplacesDeploymentId, DateTimeOffset CreatedAt);

    /// <summary>Open requests first, then those awaiting a contract, then the rest; newest first within each.</summary>
    private static async Task<Paged<HeadcountRequestResponse>> ListRequests(
        [AsParameters] PageRequest page, HeadcountRequestStatus? status, Guid? clientId, CrmDbContext db, CancellationToken ct)
    {
        var requests = db.HeadcountRequests.AsQueryable();
        if (status is { } wantedStatus)
        {
            requests = requests.Where(r => r.Status == wantedStatus);
        }

        if (clientId is { } wantedClient)
        {
            requests = requests.Where(r => r.ClientId == wantedClient);
        }

        return await Project(LiveFirst(requests).ThenByDescending(r => r.CreatedAt).ThenBy(r => r.Id), db).ToPagedAsync(page, ct);
    }

    // Statuses are stored as text, so the order is spelled out rather than left to the enum's name.
    private static IOrderedQueryable<HeadcountRequest> LiveFirst(IQueryable<HeadcountRequest> requests) =>
        requests.OrderBy(r => r.Status == HeadcountRequestStatus.Open ? 0 : r.Status == HeadcountRequestStatus.AwaitingContract ? 1 : 2);

    private static async Task<Results<Ok<HeadcountRequestResponse>, NotFound>> GetRequest(Guid id, CrmDbContext db, CancellationToken ct) =>
        await Project(db.HeadcountRequests.Where(r => r.Id == id), db).SingleOrDefaultAsync(ct) is { } request
            ? TypedResults.Ok(request)
            : TypedResults.NotFound();

    private static IQueryable<HeadcountRequestResponse> Project(IQueryable<HeadcountRequest> requests, CrmDbContext db) =>
        requests.Join(db.Clients, r => r.ClientId, c => c.Id, (r, c) => new HeadcountRequestResponse(
            r.Id, r.ClientId, c.Name, r.RoleTitle, r.Positions, r.Hires, r.Status, r.RateLineId, r.DealId, r.ReplacesDeploymentId, r.CreatedAt));
}
