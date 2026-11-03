using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Clients;

/// <summary>PATCH /api/clients/{id}: fields left out of the body are left as they are.</summary>
internal static class ChangeClient
{
    public sealed record Request(
        [property: MaxLength(200)] string? Name = null,
        ClientStatus? Status = null,
        Guid? AccountManagerId = null,
        [property: MaxLength(100)] string? Industry = null,
        [property: RegularExpression("^[A-Za-z]{2}$", ErrorMessage = "Use a two-letter country code.")] string? Country = null,
        [property: Url, MaxLength(300)] string? Website = null);

    public static async Task<Results<NoContent, NotFound>> Handle(Guid id, Request request, CrmDbContext db, CancellationToken ct)
    {
        var client = await db.Clients.SingleOrDefaultAsync(c => c.Id == id, ct);
        if (client is null)
        {
            return TypedResults.NotFound();
        }

        if (request.Name is { } name)
        {
            client.Rename(name);
            await ClientRules.EnsureNameIsFreeAsync(db, client.Name, exceptId: id, ct);
        }

        if (request.AccountManagerId is { } managerId)
        {
            await ClientRules.EnsureInternalUsersAsync(db, [managerId], "accountManagerId", ct);
            client.AssignAccountManager(managerId);
        }

        if (request.Status is { } status)
        {
            client.ChangeStatus(status);
        }

        if (request.Industry is not null || request.Country is not null || request.Website is not null)
        {
            client.Describe(request.Industry ?? client.Industry, request.Country ?? client.Country, request.Website ?? client.Website);
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
