using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Clients;

/// <summary>Routes for a client's contacts. Adding and changing contacts live in their own files.</summary>
internal static class ContactEndpoints
{
    public static void MapContacts(this RouteGroupBuilder api)
    {
        api.MapGet("/clients/{clientId:guid}/contacts", ListContacts).WithTags("Contacts").RequirePermission(Permissions.ClientsView);
        api.MapPost("/clients/{clientId:guid}/contacts", AddContact.Handle).WithTags("Contacts").RequirePermission(Permissions.ClientsManage);
        api.MapPatch("/contacts/{id:guid}", ChangeContact.Handle).WithTags("Contacts").RequirePermission(Permissions.ClientsManage);
        api.MapDelete("/contacts/{id:guid}", RemoveContact).WithTags("Contacts").RequirePermission(Permissions.ClientsManage);
    }

    public sealed record ContactResponse(Guid Id, string Name, string? Email, string? Phone, string? JobTitle, bool IsPrimary)
    {
        public static ContactResponse From(Contact c) => new(c.Id, c.Name, c.Email, c.Phone, c.JobTitle, c.IsPrimary);
    }

    /// <summary>Contacts of a client the caller can see; primary first. A client's contacts are a short, unpaged list.</summary>
    private static async Task<Results<Ok<IReadOnlyList<ContactResponse>>, NotFound>> ListContacts(Guid clientId, CrmDbContext db, CancellationToken ct)
    {
        if (!await db.Clients.AnyAsync(c => c.Id == clientId, ct))
        {
            return TypedResults.NotFound();
        }

        IReadOnlyList<ContactResponse> contacts = await db.Set<Contact>()
            .Where(c => c.ClientId == clientId)
            .OrderByDescending(c => c.IsPrimary).ThenBy(c => c.Name)
            .Select(c => new ContactResponse(c.Id, c.Name, c.Email, c.Phone, c.JobTitle, c.IsPrimary))
            .ToListAsync(ct);
        return TypedResults.Ok(contacts);
    }

    private static async Task<Results<NoContent, NotFound>> RemoveContact(Guid id, CrmDbContext db, CancellationToken ct)
    {
        var contact = await db.Set<Contact>().SingleOrDefaultAsync(c => c.Id == id, ct);
        if (contact is null)
        {
            return TypedResults.NotFound();
        }

        db.Remove(contact);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
