using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Features.Staff;
using OutsourceCrm.Api.Features.Timesheets;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Invoicing;

/// <summary>POST /api/invoice-runs: runs <see cref="InvoiceRun"/> for a month.</summary>
internal static class RunInvoices
{
    public sealed record Request([property: Required, RegularExpression(@"^\d{4}-(0[1-9]|1[0-2])$", ErrorMessage = "Use the form 2026-04.")] string Month);

    public static async Task<Ok<InvoiceRun.Result>> Handle(Request request, CrmDbContext db, CancellationToken ct) =>
        TypedResults.Ok(await InvoiceRun.RunAsync(db, BillingMonth.Of(DateOnly.ParseExact(request.Month + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture)), ct));
}
