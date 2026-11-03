using System.Linq.Expressions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

/// <summary>
/// The client's side of recruitment: the candidates submitted to them, and approving or declining each one. The
/// Client filter limits everything to the signed-in user's own client; candidates not yet submitted read as not found.
/// </summary>
internal static class PortalCandidateEndpoints
{
    public static void MapPortalCandidates(this RouteGroupBuilder portal)
    {
        var group = portal.MapGroup("").WithTags("Portal").RequirePermission(Permissions.PortalHeadcountRequest);
        group.MapGet("/candidates", ListSubmitted);
        group.MapPost("/applications/{id:guid}/approve", Approve);
        group.MapPost("/applications/{id:guid}/decline", Decline);
    }

    /// <summary>What a client sees of a candidate: no contact details, which stay with the company until a hire.</summary>
    public sealed record PortalCandidate(
        Guid ApplicationId, Guid HeadcountRequestId, string RoleTitle, string CandidateName, string? CandidateHeadline,
        ApplicationStage Stage, bool ClientApproved, string? Reason, DateTimeOffset StageChangedAt);

    private static readonly Expression<Func<Application, bool>> SubmittedToClient = a =>
        a.Stage == ApplicationStage.SubmittedToClient || a.Stage == ApplicationStage.ClientInterview
        || a.Stage == ApplicationStage.Offer || a.Stage == ApplicationStage.Hired || a.Reason == Application.DeclinedByClient;

    private static async Task<Paged<PortalCandidate>> ListSubmitted([AsParameters] PageRequest page, CrmDbContext db, CancellationToken ct) =>
        await db.Applications
            .Where(SubmittedToClient)
            .OrderByDescending(a => a.StageChangedAt).ThenBy(a => a.Id)
            .Join(db.Candidates, a => a.CandidateId, c => c.Id, (a, c) => new { a, c })
            .Join(db.HeadcountRequests, x => x.a.HeadcountRequestId, r => r.Id, (x, r) => new PortalCandidate(
                x.a.Id, r.Id, r.RoleTitle, x.c.FullName, x.c.Headline, x.a.Stage, x.a.ClientApprovedAt != null, x.a.Reason, x.a.StageChangedAt))
            .ToPagedAsync(page, ct);

    private static Task<Results<NoContent, NotFound>> Approve(Guid id, CrmDbContext db, TimeProvider clock, CancellationToken ct) =>
        ActAsync(id, db, a => a.ApproveByClient(clock.GetUtcNow()), ct);

    private static Task<Results<NoContent, NotFound>> Decline(Guid id, CrmDbContext db, TimeProvider clock, CancellationToken ct) =>
        ActAsync(id, db, a => a.DeclineByClient(clock.GetUtcNow()), ct);

    private static async Task<Results<NoContent, NotFound>> ActAsync(Guid id, CrmDbContext db, Action<Application> act, CancellationToken ct)
    {
        var application = await db.Applications.Where(SubmittedToClient).SingleOrDefaultAsync(a => a.Id == id, ct);
        if (application is null)
        {
            return TypedResults.NotFound();
        }

        act(application);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
