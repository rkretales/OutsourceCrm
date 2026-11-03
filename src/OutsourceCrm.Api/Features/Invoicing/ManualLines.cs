using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Invoicing;

/// <summary>POST /api/invoices/{id}/lines and DELETE /api/invoices/{id}/lines/{lineId}: lines added by hand to a draft, kept across rebuilds.</summary>
internal static class ManualLines
{
    public sealed record Request([property: Required, MaxLength(300)] string Description, decimal Quantity, decimal UnitPrice);

    public sealed record Response(Guid Id);

    public static async Task<Results<Created<Response>, NotFound>> Add(Guid id, Request request, CrmDbContext db, CancellationToken ct)
    {
        var invoice = await db.Invoices.Include(i => i.Lines).SingleOrDefaultAsync(i => i.Id == id, ct);
        if (invoice is null)
        {
            return TypedResults.NotFound();
        }

        var line = invoice.AddManualLine(request.Description, request.Quantity, request.UnitPrice);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/invoices/{id}", new Response(line.Id));
    }

    public static async Task<Results<NoContent, NotFound>> Remove(Guid id, Guid lineId, CrmDbContext db, CancellationToken ct)
    {
        var invoice = await db.Invoices.Include(i => i.Lines).SingleOrDefaultAsync(i => i.Id == id, ct);
        if (invoice is null)
        {
            return TypedResults.NotFound();
        }

        if (!invoice.RemoveManualLine(lineId))
        {
            return TypedResults.NotFound();
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
