using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Clients;

/// <summary>POST /api/clients</summary>
internal static class CreateClient
{
    public sealed record Request(
        [property: Required, MaxLength(200)] string Name,
        ClientStatus Status,
        Guid AccountManagerId,
        [property: MaxLength(100)] string? Industry = null,
        [property: RegularExpression("^[A-Za-z]{2}$", ErrorMessage = "Use a two-letter country code.")] string? Country = null,
        [property: Url, MaxLength(300)] string? Website = null);

    public sealed record Response(Guid Id);

    public static async Task<Created<Response>> Handle(
        Request request, CrmDbContext db, CurrentUser current, UserAccess access, TimeProvider clock, CancellationToken ct)
    {
        await ClientRules.EnsureNameIsFreeAsync(db, request.Name, exceptId: null, ct);
        await ClientRules.EnsureInternalUsersAsync(db, [request.AccountManagerId], "accountManagerId", ct);

        var client = Client.Create(request.Name, request.Status, request.AccountManagerId, clock.GetUtcNow());
        client.Describe(request.Industry, request.Country, request.Website);

        // Someone who sees only assigned clients joins the team of a client they create for someone
        // else; otherwise the client would vanish from their view the moment it was saved.
        if ((await access.GetAsync(ct)).DataScope == DataScope.Assigned)
        {
            client.JoinTeam(current.UserId);
        }

        db.Clients.Add(client);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/clients/{client.Id}", new Response(client.Id));
    }
}
