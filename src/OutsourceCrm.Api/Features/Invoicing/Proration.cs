namespace OutsourceCrm.Api.Features.Invoicing;

/// <summary>A calendar month an invoice bills.</summary>
public readonly record struct BillingMonth(int Year, int Month)
{
    public DateOnly First => new(Year, Month, 1);
    public DateOnly Last => First.AddMonths(1).AddDays(-1);
    public int Days => DateTime.DaysInMonth(Year, Month);

    public static BillingMonth Of(DateOnly day) => new(day.Year, day.Month);

    public override string ToString() => $"{Year:D4}-{Month:D2}";
}

/// <summary>A rate in effect from one day to another (open-ended when <see cref="To"/> is null).</summary>
public sealed record RatePeriod(DateOnly From, DateOnly? To, decimal Rate);

/// <summary>One stretch of a month billed at one rate: <see cref="Days"/> of the month's days, both ends included.</summary>
public sealed record SeatCharge(DateOnly From, DateOnly To, int Days, decimal Rate, decimal Amount);

/// <summary>
/// The arithmetic of a monthly per-seat charge (ADR 0005): a deployment pays its rate for the share of calendar days it
/// was active, split wherever the rate changes. Pure, so it is tested on its own.
/// </summary>
public static class Proration
{
    public static IReadOnlyList<SeatCharge> PerSeat(BillingMonth month, DateOnly deploymentStart, DateOnly? deploymentEnd, IEnumerable<RatePeriod> rates)
    {
        var activeFrom = Max(month.First, deploymentStart);
        var activeTo = Min(month.Last, deploymentEnd ?? DateOnly.MaxValue);
        if (activeFrom > activeTo)
        {
            return [];
        }

        return [.. rates
            .Select(r => (r.Rate, From: Max(activeFrom, r.From), To: Min(activeTo, r.To ?? DateOnly.MaxValue)))
            .Where(s => s.From <= s.To)
            .OrderBy(s => s.From)
            .Select(s =>
            {
                var days = s.To.DayNumber - s.From.DayNumber + 1;
                return new SeatCharge(s.From, s.To, days, s.Rate, Round(s.Rate * days / month.Days));
            })];
    }

    /// <summary>Cents, half away from zero: the rule for every invoice line and the tax.</summary>
    public static decimal Round(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    public static decimal Tax(decimal subtotal, decimal ratePercent) => Round(subtotal * ratePercent / 100m);

    private static DateOnly Max(DateOnly a, DateOnly b) => a > b ? a : b;

    private static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;
}
