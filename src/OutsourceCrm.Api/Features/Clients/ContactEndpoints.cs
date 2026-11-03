using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Clients;

internal static class ContactEndpoints
{
    public static void MapContacts(this RouteGroupBuilder api)
    {
        api.MapGet("/clients/{clientId:guid}/contacts", ListContacts).WithTags("Contacts").RequirePermission(Permissions.ClientsView);
        api.MapPost("/clients/{clientId:guid}/contacts", AddContact).WithTags("Contacts").RequirePermission(Permissions.ClientsManage);
        api.MapPatch("/contacts/{id:guid}", ChangeContact).WithTags("Contacts").RequirePermission(Permissions.ClientsManage);
        api.MapDelete("/contacts/{id:guid}", RemoveContact).WithTags("Contacts").RequirePermission(Permissions.ClientsManage);
    }

    public sealed record ContactResponse(Guid Id, string Name, string? Email, string? Phone, string? JobTitle, bool IsPrimary);

    public sealed record AddContactRequest(
        [property: Required, MaxLength(200)] string Name,
        [property: EmailAddress, MaxLength(256)] string? Email = null,
        [property: MaxLength(50)] string? Phone = null,
        [property: MaxLength(100)] string? JobTitle = null,
        bool IsPrimary = false);

    public sealed record ChangeContactRequest(
        [property: MaxLength(200)] string? Name = null,
        [property: EmailAddress, MaxLength(256)] string? Email = null,
        [property: MaxLength(50)] string? Phone = null,
        [property: MaxLength(100)] string? JobTitle = null,
        bool? IsPrimary = null);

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

    private static async Task<Results<Created<ContactResponse>, NotFound>> AddContact(
        Guid clientId, AddContactRequest request, CrmDbContext db, CancellationToken ct)
    {
        if (!await db.Clients.AnyAsync(c => c.Id == clientId, ct))
        {
            return TypedResults.NotFound();
        }

        var contact = Contact.Create(clientId, request.Name);
        contact.Change(request.Name, request.Email, request.Phone, request.JobTitle);
        await db.InTransactionAsync(async () =>
        {
            if (request.IsPrimary)
            {
                await MakePrimaryAsync(db, contact, ct);
            }

            db.Add(contact);
            return await db.SaveChangesAsync(ct);
        }, ct);
        return TypedResults.Created($"/api/contacts/{contact.Id}",
            new ContactResponse(contact.Id, contact.Name, contact.Email, contact.Phone, contact.JobTitle, contact.IsPrimary));
    }

    private static async Task<Results<NoContent, NotFound>> ChangeContact(Guid id, ChangeContactRequest request, CrmDbContext db, CancellationToken ct)
    {
        var contact = await db.Set<Contact>().SingleOrDefaultAsync(c => c.Id == id, ct);
        if (contact is null)
        {
            return TypedResults.NotFound();
        }

        contact.Change(request.Name ?? contact.Name, request.Email ?? contact.Email, request.Phone ?? contact.Phone, request.JobTitle ?? contact.JobTitle);
        await db.InTransactionAsync(async () =>
        {
            if (request.IsPrimary == true)
            {
                await MakePrimaryAsync(db, contact, ct);
            }
            else if (request.IsPrimary == false)
            {
                contact.MarkPrimary(false);
            }

            return await db.SaveChangesAsync(ct);
        }, ct);
        return TypedResults.NoContent();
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

    /// <summary>Makes <paramref name="contact"/> the client's primary contact, demoting the current one. Call inside a transaction.</summary>
    private static async Task MakePrimaryAsync(CrmDbContext db, Contact contact, CancellationToken ct)
    {
        var current = await db.Set<Contact>().Where(c => c.ClientId == contact.ClientId && c.IsPrimary && c.Id != contact.Id).ToListAsync(ct);
        current.ForEach(c => c.MarkPrimary(false));
        if (current.Count > 0)
        {
            // The unique index allows one primary at a time, so the demotion must reach the database first.
            await db.SaveChangesAsync(ct);
        }

        contact.MarkPrimary(true);
    }
}
