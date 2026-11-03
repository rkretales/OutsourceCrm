using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Clients;

/// <summary>PATCH /api/contacts/{id}: fields left out are kept; an empty string clears an optional field.</summary>
internal static class ChangeContact
{
    public sealed record Request(
        [property: MaxLength(200)] string? Name = null,
        [property: EmailAddress, MaxLength(256)] string? Email = null,
        [property: MaxLength(50)] string? Phone = null,
        [property: MaxLength(100)] string? JobTitle = null,
        bool? IsPrimary = null);

    public static async Task<Results<NoContent, NotFound>> Handle(Guid id, Request request, CrmDbContext db, CancellationToken ct)
    {
        var contact = await db.Set<Contact>().SingleOrDefaultAsync(c => c.Id == id, ct);
        if (contact is null)
        {
            return TypedResults.NotFound();
        }

        contact.Change(request.Name ?? contact.Name, request.Email ?? contact.Email, request.Phone ?? contact.Phone, request.JobTitle ?? contact.JobTitle);
        if (request.IsPrimary == true)
        {
            await PrimaryContact.SaveAsPrimaryAsync(db, contact, ct);
        }
        else
        {
            if (request.IsPrimary == false)
            {
                contact.MarkPrimary(false);
            }

            await db.SaveChangesAsync(ct);
        }

        return TypedResults.NoContent();
    }
}
