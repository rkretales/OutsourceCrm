using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Invoicing;

/// <summary>POST /api/invoices/{id}/issue: numbers the draft for the company and year, dates it today and makes it final.</summary>
internal static class IssueInvoice
{
    public sealed record Response(string Number, DateOnly IssuedOn, DateOnly DueOn);

    public static async Task<Results<Ok<Response>, NotFound>> Handle(Guid id, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct)
    {
        var invoice = await db.Invoices.Include(i => i.Lines).SingleOrDefaultAsync(i => i.Id == id, ct);
        if (invoice is null)
        {
            return TypedResults.NotFound();
        }

        var today = await calendar.TodayAsync(ct);
        var terms = await db.Contracts.Where(c => c.Id == invoice.ContractId).Select(c => c.PaymentTermsDays).SingleAsync(ct);
        // The sequence's version (and its key, for the first issue of a year) stops two issues taking one number; the loser gets a 409.
        invoice.Issue(await InvoiceNumbers.NextAsync(db, invoice.CompanyId, today.Year, ct), today, terms);
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(new Response(invoice.Number!, invoice.IssuedOn!.Value, invoice.DueOn!.Value));
    }
}
