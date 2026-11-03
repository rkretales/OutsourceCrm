using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Infrastructure;

namespace OutsourceCrm.UnitTests.Contracts;

public sealed class ContractTests
{
    private static readonly DateOnly Jan1 = new(2026, 1, 1);

    private static Contract TwelveMonths() => Contract.Create(Guid.CreateVersion7(), Jan1, new DateOnly(2026, 12, 31), paymentTermsDays: 30);

    [Fact]
    public void Two_lines_for_the_same_role_cannot_cover_the_same_day()
    {
        var contract = TwelveMonths();
        contract.AddRateLine("Senior Developer", BillingModel.PerSeatMonthly, 4200m, Jan1, new DateOnly(2026, 6, 30));

        var error = Should.Throw<FieldValidationException>(() =>
            contract.AddRateLine("Senior Developer", BillingModel.PerSeatMonthly, 4500m, new DateOnly(2026, 6, 30), null));

        error.Field.ShouldBe("effectiveFrom");
    }

    [Fact]
    public void A_rate_change_starts_the_day_after_the_old_rate_ends()
    {
        var contract = TwelveMonths();
        contract.AddRateLine("Senior Developer", BillingModel.PerSeatMonthly, 4200m, Jan1, new DateOnly(2026, 6, 30));

        contract.AddRateLine("Senior Developer", BillingModel.PerSeatMonthly, 4500m, new DateOnly(2026, 7, 1), null);

        contract.RateLines.Count.ShouldBe(2);
    }

    [Fact]
    public void Different_roles_can_run_at_the_same_time()
    {
        var contract = TwelveMonths();
        contract.AddRateLine("Senior Developer", BillingModel.PerSeatMonthly, 4200m, Jan1, null);

        contract.AddRateLine("QA Analyst", BillingModel.Hourly, 18.5m, Jan1, null);

        contract.RateLines.Count.ShouldBe(2);
    }

    [Fact]
    public void Role_names_are_compared_ignoring_case_and_spacing()
    {
        var contract = TwelveMonths();
        contract.AddRateLine("Senior Developer", BillingModel.PerSeatMonthly, 4200m, Jan1, null);

        Should.Throw<FieldValidationException>(() => contract.AddRateLine(" senior developer ", BillingModel.PerSeatMonthly, 4300m, Jan1, null));
    }

    [Fact]
    public void A_rate_line_must_fall_within_the_contract()
    {
        var contract = TwelveMonths();

        Should.Throw<FieldValidationException>(() =>
            contract.AddRateLine("Senior Developer", BillingModel.PerSeatMonthly, 4200m, new DateOnly(2025, 12, 1), null))
            .Field.ShouldBe("effectiveFrom");
        Should.Throw<FieldValidationException>(() =>
            contract.AddRateLine("Senior Developer", BillingModel.PerSeatMonthly, 4200m, Jan1, new DateOnly(2027, 1, 31)))
            .Field.ShouldBe("effectiveTo");
    }

    [Fact]
    public void A_rate_must_be_positive()
    {
        Should.Throw<FieldValidationException>(() => TwelveMonths().AddRateLine("QA Analyst", BillingModel.Hourly, 0m, Jan1, null))
            .Field.ShouldBe("rate");
    }

    [Fact]
    public void Ending_a_rate_line_frees_the_dates_after_it()
    {
        var contract = TwelveMonths();
        var line = contract.AddRateLine("Senior Developer", BillingModel.PerSeatMonthly, 4200m, Jan1, null);

        contract.SetRateLineLastDay(line.Id, new DateOnly(2026, 3, 31));
        contract.AddRateLine("Senior Developer", BillingModel.PerSeatMonthly, 4400m, new DateOnly(2026, 4, 1), null);

        line.EffectiveTo.ShouldBe(new DateOnly(2026, 3, 31));
    }

    [Theory]
    [InlineData("2025-12-31", ContractStatus.Upcoming)]
    [InlineData("2026-01-01", ContractStatus.Active)]
    [InlineData("2026-12-31", ContractStatus.Active)]
    [InlineData("2027-01-01", ContractStatus.Ended)]
    public void A_contract_is_active_from_its_start_to_its_end_date_inclusive(string today, ContractStatus expected)
    {
        TwelveMonths().StatusOn(DateOnly.Parse(today, System.Globalization.CultureInfo.InvariantCulture)).ShouldBe(expected);
    }

    [Fact]
    public void A_contract_without_an_end_date_never_ends()
    {
        Contract.Create(Guid.CreateVersion7(), Jan1, endDate: null, paymentTermsDays: 30).StatusOn(new DateOnly(2040, 1, 1))
            .ShouldBe(ContractStatus.Active);
    }

    [Fact]
    public void The_end_date_cannot_come_before_the_start_date()
    {
        Should.Throw<FieldValidationException>(() => Contract.Create(Guid.CreateVersion7(), Jan1, new DateOnly(2025, 12, 31), 30))
            .Field.ShouldBe("endDate");
    }

    [Theory]
    [InlineData("0.004")]
    [InlineData("10.005")]
    [InlineData("10000000000000000")]
    public void A_rate_has_at_most_two_decimals_and_fits_the_money_column(string rate)
    {
        Should.Throw<FieldValidationException>(() =>
            TwelveMonths().AddRateLine("QA Analyst", BillingModel.Hourly, decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture), Jan1, null))
            .Field.ShouldBe("rate");
    }

    [Fact]
    public void A_rate_line_needs_a_role()
    {
        Should.Throw<FieldValidationException>(() => TwelveMonths().AddRateLine("  ", BillingModel.Hourly, 18m, Jan1, null))
            .Field.ShouldBe("roleTitle");
    }

    [Fact]
    public void Moving_the_start_date_past_existing_rates_is_reported_on_the_start_date()
    {
        var contract = TwelveMonths();
        contract.AddRateLine("QA Analyst", BillingModel.Hourly, 18m, Jan1, null);

        Should.Throw<FieldValidationException>(() => contract.ChangeTerms(new DateOnly(2026, 2, 1), new DateOnly(2026, 12, 31), 30, null))
            .Field.ShouldBe("startDate");
    }

    [Fact]
    public void The_rate_card_of_an_ended_contract_is_kept_as_it_was()
    {
        var contract = TwelveMonths();

        Should.Throw<DomainException>(() => contract.EnsureRateCardOpenOn(new DateOnly(2027, 1, 1)));
        Should.NotThrow(() => contract.EnsureRateCardOpenOn(new DateOnly(2026, 12, 31)));
    }

    [Fact]
    public void A_rate_line_can_be_reopened_to_run_with_the_contract()
    {
        var contract = TwelveMonths();
        var line = contract.AddRateLine("QA Analyst", BillingModel.Hourly, 18m, Jan1, new DateOnly(2026, 3, 31));

        contract.SetRateLineLastDay(line.Id, null);

        line.EffectiveTo.ShouldBeNull();
    }
}
