using Microsoft.AspNetCore.Http.HttpResults;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Invoicing;

/// <summary>Routes for invoices. Slices with rules live in their own files.</summary>
internal static class InvoiceEndpoints
{
    public static void MapInvoices(this RouteGroupBuilder api)
    {
        api.MapPost("/invoice-runs", RunInvoices.Handle).WithTags("Invoices").RequirePermission(Permissions.InvoicesManage);

        var invoices = api.MapGroup("/invoices").WithTags("Invoices");
        invoices.MapGet("/", ListInvoices).RequirePermission(Permissions.InvoicesView);
        invoices.MapGet("/{id:guid}", GetInvoice).RequirePermission(Permissions.InvoicesView);
        invoices.MapPost("/{id:guid}/lines", ManualLines.Add).RequirePermission(Permissions.InvoicesManage);
        invoices.MapDelete("/{id:guid}/lines/{lineId:guid}", ManualLines.Remove).RequirePermission(Permissions.InvoicesManage);
        invoices.MapPost("/{id:guid}/issue", IssueInvoice.Handle).RequirePermission(Permissions.InvoicesIssue);
        invoices.MapPost("/{id:guid}/void", VoidInvoice.Handle).RequirePermission(Permissions.InvoicesIssue);
        invoices.MapPost("/{id:guid}/payment", RecordPayment.Handle).RequirePermission(Permissions.InvoicesIssue);
    }

    /// <summary>Drafts first, then the most recent months. <paramref name="overdue"/> keeps issued invoices past their due date.</summary>
    private static async Task<Paged<InvoiceListItem>> ListInvoices(
        [AsParameters] PageRequest page, InvoiceStatus? status, bool? overdue, Guid? clientId, CrmDbContext db, CompanyCalendar calendar,
        CancellationToken ct)
    {
        var today = await calendar.TodayAsync(ct);
        var invoices = db.Invoices.AsQueryable();
        if (status is { } wanted)
        {
            invoices = invoices.Where(i => i.Status == wanted);
        }

        if (overdue == true)
        {
            invoices = invoices.Where(i => i.Status == InvoiceStatus.Issued && i.DueOn < today);
        }

        if (clientId is { } client)
        {
            invoices = invoices.Where(i => i.ClientId == client);
        }

        return await InvoiceViews.PageAsync(
            invoices.OrderBy(i => i.Status == InvoiceStatus.Draft ? 0 : 1).ThenByDescending(i => i.Month).ThenByDescending(i => i.Number).ThenBy(i => i.Id),
            db, page, today, ct);
    }

    private static async Task<Results<Ok<InvoiceDetail>, NotFound>> GetInvoice(Guid id, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct) =>
        await InvoiceViews.FindAsync(db.Invoices.Where(i => i.Id == id), db, await calendar.TodayAsync(ct), ct) is { } invoice
            ? TypedResults.Ok(invoice)
            : TypedResults.NotFound();
}

/// <summary>The client's invoices: issued, paid and voided. Drafts are the company's own business and read as not found.</summary>
internal static class PortalInvoiceEndpoints
{
    public static void MapPortalInvoices(this RouteGroupBuilder portal)
    {
        var invoices = portal.MapGroup("/invoices").WithTags("Portal").RequirePermission(Permissions.PortalInvoicesView);
        invoices.MapGet("/", ListInvoices);
        invoices.MapGet("/{id:guid}", GetInvoice);
    }

    private static async Task<Paged<InvoiceListItem>> ListInvoices([AsParameters] PageRequest page, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct) =>
        await InvoiceViews.PageAsync(
            db.Invoices.Where(i => i.Status != InvoiceStatus.Draft).OrderByDescending(i => i.IssuedOn).ThenByDescending(i => i.Number),
            db, page, await calendar.TodayAsync(ct), ct);

    private static async Task<Results<Ok<InvoiceDetail>, NotFound>> GetInvoice(Guid id, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct) =>
        await InvoiceViews.FindAsync(db.Invoices.Where(i => i.Id == id && i.Status != InvoiceStatus.Draft), db, await calendar.TodayAsync(ct), ct) is { } invoice
            ? TypedResults.Ok(invoice with { Warnings = [] })
            : TypedResults.NotFound();
}
