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

/// <summary>POST /api/invoice-runs: runs <see cref="InvoiceRun"/> for a month that has started, in the company's calendar.</summary>
internal static class RunInvoices
{
    public sealed record Request([property: Required, RegularExpression(@"^\d{4}-(0[1-9]|1[0-2])$", ErrorMessage = "Use the form 2026-04.")] string Month);

    public static async Task<Ok<InvoiceRun.Result>> Handle(Request request, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct)
    {
        var month = BillingMonth.Of(DateOnly.ParseExact(request.Month + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture));
        // A future month would claim hours approved since, and bill seats for days not yet worked.
        if (month.First > await calendar.TodayAsync(ct))
        {
            throw new FieldValidationException("month", ["This month has not started yet."]);
        }

        return TypedResults.Ok(await InvoiceRun.RunAsync(db, month, ct));
    }
}
