using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Requests;

/// <summary>
/// POST /api/requests/{id}/messages (a public reply or an internal note) and POST /api/portal/requests/{id}/messages
/// (the client, always public). A client reply while the company waits on them opens the request again.
/// </summary>
internal static class PostMessage
{
    public sealed record Request([property: Required, MaxLength(4000)] string Body, bool InternalNote = false);

    public sealed record PortalRequest([property: Required, MaxLength(4000)] string Body);

    public sealed record Response(Guid Id);

    public static Task<Results<Created<Response>, NotFound>> Handle(
        Guid id, Request request, CrmDbContext db, CurrentUser current, TimeProvider clock, CancellationToken ct) =>
        PostAsync(id, db, r => r.AddMessage(new MessageAuthor(current.UserId, FromCompany: true), request.Body, request.InternalNote, clock.GetUtcNow()), ct);

    public static Task<Results<Created<Response>, NotFound>> HandlePortal(
        Guid id, PortalRequest request, CrmDbContext db, CurrentUser current, TimeProvider clock, CancellationToken ct) =>
        PostAsync(id, db, r => r.AddMessage(new MessageAuthor(current.UserId, FromCompany: false), request.Body, isInternalNote: false, clock.GetUtcNow()), ct);

    private static async Task<Results<Created<Response>, NotFound>> PostAsync(
        Guid id, CrmDbContext db, Func<ClientRequest, RequestMessage> post, CancellationToken ct)
    {
        var request = await db.Requests.Include(r => r.Messages).Include(r => r.History).SingleOrDefaultAsync(r => r.Id == id, ct);
        if (request is null)
        {
            return TypedResults.NotFound();
        }

        var message = post(request);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/requests/{id}", new Response(message.Id));
    }
}
