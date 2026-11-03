using System.Globalization;

namespace OutsourceCrm.Api.Features.Invoicing;

/// <summary>A per-seat deployment to bill for the month, with every rate its role had on the contract.</summary>
public sealed record SeatInput(Guid DeploymentId, string StaffName, string RoleTitle, DateOnly Start, DateOnly? End, IReadOnlyList<RatePeriod> Rates);

/// <summary>One day's approved, not yet invoiced hours, at the hourly rate in effect that day.</summary>
public sealed record HoursInput(Guid DeploymentId, string StaffName, string RoleTitle, DateOnly Day, decimal Hours, decimal Rate);

/// <summary>Works out an invoice's lines from what was delivered. Pure, so the billing rules are tested on their own.</summary>
public static class InvoiceLines
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-GB");

    public static IReadOnlyList<InvoiceLineDraft> Build(BillingMonth month, IEnumerable<SeatInput> seats, IEnumerable<HoursInput> hours) =>
        [.. SeatLines(month, seats), .. HourLines(month, hours)];

    private static IEnumerable<InvoiceLineDraft> SeatLines(BillingMonth month, IEnumerable<SeatInput> seats) =>
        from seat in seats
        from charge in Proration.PerSeat(month, seat.Start, seat.End, seat.Rates)
        select new InvoiceLineDraft(
            InvoiceLineKind.Seat,
            string.Create(English, $"{seat.StaffName}, {seat.RoleTitle}: {charge.From:d MMM} to {charge.To:d MMM} ({charge.Days} of {month.Days} days)"),
            charge.Days,
            charge.Rate,
            charge.Amount,
            seat.DeploymentId,
            month.First);

    /// <summary>One line per person, rate and month worked. Hours approved late from an earlier month say so.</summary>
    private static IEnumerable<InvoiceLineDraft> HourLines(BillingMonth month, IEnumerable<HoursInput> hours) =>
        hours
            .GroupBy(h => (h.DeploymentId, h.StaffName, h.RoleTitle, h.Rate, Worked: BillingMonth.Of(h.Day)))
            .OrderBy(g => g.Key.Worked.First).ThenBy(g => g.Key.StaffName, StringComparer.Ordinal)
            .Select(g =>
            {
                var quantity = g.Sum(h => h.Hours);
                var when = g.Key.Worked == month
                    ? string.Create(English, $"hours in {g.Key.Worked.First:MMMM yyyy}")
                    : string.Create(English, $"hours approved late from {g.Key.Worked.First:MMMM yyyy}");
                return new InvoiceLineDraft(
                    InvoiceLineKind.Hours, $"{g.Key.StaffName}, {g.Key.RoleTitle}: {when}", quantity, g.Key.Rate, Proration.Round(quantity * g.Key.Rate),
                    g.Key.DeploymentId, null);
            });
}
