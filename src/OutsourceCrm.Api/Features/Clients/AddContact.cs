using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Clients;

/// <summary>POST /api/clients/{clientId}/contacts</summary>
internal static class AddContact
{
    public sealed record Request(
        [property: Required, MaxLength(200)] string Name,
        [property: EmailAddress, MaxLength(256)] string? Email = null,
        [property: MaxLength(50)] string? Phone = null,
        [property: MaxLength(100)] string? JobTitle = null,
        bool IsPrimary = false);

    public static async Task<Results<Created<ContactEndpoints.ContactResponse>, NotFound>> Handle(
        Guid clientId, Request request, CrmDbContext db, CancellationToken ct)
    {
        if (!await db.Clients.AnyAsync(c => c.Id == clientId, ct))
        {
            return TypedResults.NotFound();
        }

        var contact = Contact.Create(clientId, request.Name, request.Email, request.Phone, request.JobTitle);
        db.Add(contact);
        if (request.IsPrimary)
        {
            await PrimaryContact.SaveAsPrimaryAsync(db, contact, ct);
        }
        else
        {
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Created($"/api/contacts/{contact.Id}", ContactEndpoints.ContactResponse.From(contact));
    }
}
