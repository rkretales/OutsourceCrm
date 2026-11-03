using OutsourceCrm.Api.Features.Invoicing;

namespace OutsourceCrm.UnitTests.Invoicing;

public sealed class ProrationTests
{
    private static readonly BillingMonth April = new(2026, 4); // 30 days

    private static RatePeriod Rate(decimal rate, DateOnly from, DateOnly? to = null) => new(from, to, rate);

    [Fact]
    public void A_deployment_active_all_month_is_billed_the_full_rate()
    {
        var charges = Proration.PerSeat(April, new DateOnly(2026, 1, 5), null, [Rate(3000m, new DateOnly(2026, 1, 1))]);

        charges.ShouldHaveSingleItem().ShouldBe(new SeatCharge(new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 30), 30, 3000m, 3000m));
    }

    [Fact]
    public void A_mid_month_start_is_billed_by_calendar_day_including_the_start_day()
    {
        var charge = Proration.PerSeat(April, new DateOnly(2026, 4, 16), null, [Rate(3000m, new DateOnly(2026, 1, 1))]).ShouldHaveSingleItem();

        (charge.Days, charge.Amount).ShouldBe((15, 1500m));
    }

    [Fact]
    public void A_deployment_starting_and_ending_on_the_same_day_is_one_day()
    {
        var charge = Proration.PerSeat(April, new DateOnly(2026, 4, 10), new DateOnly(2026, 4, 10), [Rate(3000m, new DateOnly(2026, 1, 1))])
            .ShouldHaveSingleItem();

        (charge.Days, charge.Amount).ShouldBe((1, 100m));
    }

    [Fact]
    public void A_rate_change_mid_month_splits_the_month_at_the_effective_date()
    {
        var charges = Proration.PerSeat(April, new DateOnly(2026, 1, 5), null,
        [
            Rate(3000m, new DateOnly(2026, 1, 1), new DateOnly(2026, 4, 20)),
            Rate(3300m, new DateOnly(2026, 4, 21)),
        ]);

        charges.Select(c => (c.From.Day, c.To.Day, c.Days, c.Amount)).ShouldBe([(1, 20, 20, 2000m), (21, 30, 10, 1100m)]);
    }

    [Fact]
    public void Nothing_is_billed_for_a_month_the_deployment_does_not_touch()
    {
        Proration.PerSeat(April, new DateOnly(2026, 5, 1), null, [Rate(3000m, new DateOnly(2026, 1, 1))]).ShouldBeEmpty();
        Proration.PerSeat(April, new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 31), [Rate(3000m, new DateOnly(2026, 1, 1))]).ShouldBeEmpty();
    }

    [Fact]
    public void Days_with_no_rate_in_effect_are_not_billed()
    {
        var charge = Proration.PerSeat(April, new DateOnly(2026, 1, 5), null, [Rate(3000m, new DateOnly(2026, 4, 11))]).ShouldHaveSingleItem();

        (charge.From.Day, charge.Days).ShouldBe((11, 20));
    }

    [Fact]
    public void February_in_a_leap_year_has_twenty_nine_days()
    {
        var charge = Proration.PerSeat(new BillingMonth(2028, 2), new DateOnly(2028, 2, 15), null, [Rate(2900m, new DateOnly(2028, 1, 1))])
            .ShouldHaveSingleItem();

        (charge.Days, charge.Amount).ShouldBe((15, 1500m));
    }

    [Theory]
    [InlineData("2.345", "2.35")]
    [InlineData("2.344", "2.34")]
    [InlineData("-2.345", "-2.35")]
    public void Amounts_round_to_cents_half_away_from_zero(string value, string expected)
    {
        Proration.Round(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture))
            .ShouldBe(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Each_line_is_rounded_before_the_lines_are_added_up()
    {
        // 3 people, 1 day each of 31 in May at 1000: 32.258... rounds to 32.26 per line.
        var charge = Proration.PerSeat(new BillingMonth(2026, 5), new DateOnly(2026, 5, 31), null, [Rate(1000m, new DateOnly(2026, 1, 1))])
            .ShouldHaveSingleItem();

        charge.Amount.ShouldBe(32.26m);
    }

    [Fact]
    public void Tax_is_the_rate_applied_to_the_subtotal_then_rounded()
    {
        Proration.Tax(1234.55m, 12m).ShouldBe(148.15m);
    }
}
