using OutsourceCrm.Api.Features.Contracts;

namespace OutsourceCrm.Api.Features.Invoicing;

public static class SeatRates
{
    /// <summary>
    /// Every per-seat rate <paramref name="roleTitle"/> has had on the contract, so a mid-month rate change splits the
    /// month. A rate with no last day runs with the contract, so it stops when the contract ends.
    /// </summary>
    public static List<RatePeriod> For(Contract contract, string roleTitle) =>
        [.. contract.RateLines
            .Where(l => l.BillingModel == BillingModel.PerSeatMonthly && string.Equals(l.RoleTitle, roleTitle, StringComparison.OrdinalIgnoreCase))
            .Select(l => new RatePeriod(l.EffectiveFrom, l.EffectiveTo ?? contract.EndDate, l.Rate))];
}
