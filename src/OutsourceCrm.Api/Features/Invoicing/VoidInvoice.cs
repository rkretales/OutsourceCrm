using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Invoicing;

/// <summary>
/// POST /api/invoices/{id}/void: cancels an issued invoice. Its hours and seat-months are released, so the next run
/// bills them again; its number is never reused.
/// </summary>
internal static class VoidInvoice
{
    public static async Task<Results<NoContent, NotFound>> Handle(Guid id, CrmDbContext db, CancellationToken ct)
    {
        var invoice = await db.Invoices.SingleOrDefaultAsync(i => i.Id == id, ct);
        if (invoice is null)
        {
            return TypedResults.NotFound();
        }

        invoice.Void();
        foreach (var timesheet in await db.Timesheets.Where(t => t.InvoicedBy.Contains(id)).ToListAsync(ct))
        {
            timesheet.ReleaseInvoice(id);
        }

        // Seat-months need no release: the run only skips months billed on issued or paid invoices.
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
