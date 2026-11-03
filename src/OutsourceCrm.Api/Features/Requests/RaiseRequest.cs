using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Requests;

/// <summary>
/// POST /api/requests (someone at the company, on a client's behalf) and POST /api/portal/requests (the client). The SLA
/// clocks start now.
/// </summary>
internal static class RaiseRequest
{
    public sealed record Request(
        Guid ClientId, [property: Required, MaxLength(200)] string Title, RequestCategory Category, RequestPriority Priority,
        [property: Required, MaxLength(4000)] string Body);

    public sealed record PortalRequest(
        [property: Required, MaxLength(200)] string Title, RequestCategory Category, RequestPriority Priority, [property: Required, MaxLength(4000)] string Body);

    public sealed record Response(Guid Id);

    public static async Task<Created<Response>> Handle(Request request, CrmDbContext db, CurrentUser current, TimeProvider clock, CancellationToken ct)
    {
        if (!await db.Clients.AnyAsync(c => c.Id == request.ClientId, ct))
        {
            throw new FieldValidationException("clientId", ["Choose a client you can see."]);
        }

        return await SaveAsync(db, ClientRequest.Raise(
            request.ClientId, request.Title, request.Category, request.Priority, request.Body, new MessageAuthor(current.UserId, FromCompany: true),
            clock.GetUtcNow()), ct);
    }

    public static Task<Created<Response>> HandlePortal(PortalRequest request, CrmDbContext db, CurrentUser current, TimeProvider clock, CancellationToken ct) =>
        SaveAsync(db, ClientRequest.Raise(
            current.ClientId!.Value, request.Title, request.Category, request.Priority, request.Body, new MessageAuthor(current.UserId, FromCompany: false),
            clock.GetUtcNow()), ct);

    private static async Task<Created<Response>> SaveAsync(CrmDbContext db, ClientRequest request, CancellationToken ct)
    {
        db.Requests.Add(request);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/requests/{request.Id}", new Response(request.Id));
    }
}
