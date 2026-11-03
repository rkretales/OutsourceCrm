using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Invoicing;

public sealed record InvoiceListItem(
    Guid Id, string? Number, Guid ClientId, string ClientName, string Month, InvoiceStatus Status, bool IsOverdue, decimal Total, DateOnly? DueOn);

public sealed record InvoiceLineResponse(Guid Id, InvoiceLineKind Kind, string Description, decimal Quantity, decimal UnitPrice, decimal Amount);

public sealed record InvoiceDetail(
    Guid Id, string? Number, Guid ClientId, string ClientName, Guid ContractId, string? ContractReference, string Month, InvoiceStatus Status,
    bool IsOverdue, DateOnly? IssuedOn, DateOnly? DueOn, DateOnly? PaidOn, decimal Subtotal, decimal TaxRatePercent, decimal Tax, decimal Total,
    IReadOnlyList<string> Warnings, IReadOnlyList<InvoiceLineResponse> Lines);

/// <summary>Invoices as people read them. The same shapes serve finance and the client portal: invoices hold no cost or margin.</summary>
public static class InvoiceViews
{
    private sealed record Row(Invoice Invoice, string ClientName, string? ContractReference);

    public static async Task<Paged<InvoiceListItem>> PageAsync(IQueryable<Invoice> invoices, CrmDbContext db, PageRequest page, DateOnly today, CancellationToken ct)
    {
        var rows = await WithNames(invoices, db).ToPagedAsync(page, ct);
        return new Paged<InvoiceListItem>(
            [.. rows.Items.Select(r => new InvoiceListItem(
                r.Invoice.Id, r.Invoice.Number, r.Invoice.ClientId, r.ClientName, r.Invoice.BillingMonth.ToString(), r.Invoice.Status,
                r.Invoice.IsOverdueOn(today), r.Invoice.Total, r.Invoice.DueOn))],
            rows.Page, rows.PageSize, rows.Total);
    }

    public static async Task<InvoiceDetail?> FindAsync(IQueryable<Invoice> invoices, CrmDbContext db, DateOnly today, CancellationToken ct)
    {
        if (await WithNames(invoices.Include(i => i.Lines), db).SingleOrDefaultAsync(ct) is not { } row)
        {
            return null;
        }

        var i = row.Invoice;
        return new InvoiceDetail(
            i.Id, i.Number, i.ClientId, row.ClientName, i.ContractId, row.ContractReference, i.BillingMonth.ToString(), i.Status, i.IsOverdueOn(today),
            i.IssuedOn, i.DueOn, i.PaidOn, i.Subtotal, i.TaxRatePercent, i.Tax, i.Total, i.Warnings,
            [.. i.Lines.OrderBy(l => l.Kind).ThenBy(l => l.Description, StringComparer.Ordinal)
                .Select(l => new InvoiceLineResponse(l.Id, l.Kind, l.Description, l.Quantity, l.UnitPrice, l.Amount))]);
    }

    private static IQueryable<Row> WithNames(IQueryable<Invoice> invoices, CrmDbContext db) =>
        from i in invoices
        join c in db.Clients on i.ClientId equals c.Id
        join k in db.Contracts on i.ContractId equals k.Id
        select new Row(i, c.Name, k.Reference);
}
