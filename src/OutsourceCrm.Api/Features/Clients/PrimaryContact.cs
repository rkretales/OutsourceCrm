using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Clients;

internal static class PrimaryContact
{
    /// <summary>
    /// Makes <paramref name="contact"/> the client's primary contact and saves, demoting the current one
    /// first: the partial unique index allows one primary at a time. Runs in a transaction so the
    /// demotion never lands without the promotion.
    /// </summary>
    public static Task SaveAsPrimaryAsync(CrmDbContext db, Contact contact, CancellationToken ct) =>
        db.InTransactionAsync(async () =>
        {
            var current = await db.Set<Contact>().Where(c => c.ClientId == contact.ClientId && c.IsPrimary && c.Id != contact.Id).ToListAsync(ct);
            if (current.Count > 0)
            {
                current.ForEach(c => c.MarkPrimary(false));
                await db.SaveChangesAsync(ct);
            }

            contact.MarkPrimary(true);
            return await db.SaveChangesAsync(ct);
        }, ct);
}
