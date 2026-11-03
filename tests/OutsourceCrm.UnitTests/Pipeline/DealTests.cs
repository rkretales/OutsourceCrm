using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Features.Pipeline;
using OutsourceCrm.Api.Infrastructure;

namespace OutsourceCrm.UnitTests.Pipeline;

public sealed class DealTests
{
    private static readonly DateOnly Today = new(2026, 3, 10);

    private static Deal FiveDevelopers(DealKind kind = DealKind.Expansion) =>
        Deal.Open(Guid.CreateVersion7(), kind, "Five more developers", Guid.CreateVersion7(), seats: 5, "Senior Developer", 4200m, Today.AddMonths(1));

    [Fact]
    public void A_deal_is_worth_its_seats_times_the_monthly_rate()
    {
        FiveDevelopers().MonthlyValue.ShouldBe(21_000m);
    }

    [Theory]
    [InlineData(DealStage.Lead, 2_100)]
    [InlineData(DealStage.Qualified, 5_250)]
    [InlineData(DealStage.Proposal, 10_500)]
    [InlineData(DealStage.Negotiation, 15_750)]
    public void The_weighted_value_follows_the_stage_probability(DealStage stage, decimal weighted)
    {
        var deal = FiveDevelopers();
        deal.MoveTo(stage);

        deal.WeightedValue.ShouldBe(weighted);
    }

    [Fact]
    public void Won_and_lost_deals_count_nothing_towards_the_forecast()
    {
        var won = FiveDevelopers();
        won.Win(Today);
        var lost = FiveDevelopers();
        lost.Lose("Chose another vendor", Today);

        won.WeightedValue.ShouldBe(0m);
        lost.WeightedValue.ShouldBe(0m);
    }

    [Fact]
    public void An_open_deal_can_move_backwards()
    {
        var deal = FiveDevelopers();
        deal.MoveTo(DealStage.Negotiation);

        deal.MoveTo(DealStage.Qualified);

        deal.Stage.ShouldBe(DealStage.Qualified);
    }

    [Fact]
    public void A_won_deal_is_final()
    {
        var deal = FiveDevelopers();
        deal.Win(Today);

        Should.Throw<DomainException>(() => deal.MoveTo(DealStage.Proposal));
        Should.Throw<DomainException>(() => deal.Lose("Changed our minds", Today));
    }

    [Fact]
    public void Losing_a_deal_needs_a_reason()
    {
        var error = Should.Throw<FieldValidationException>(() => FiveDevelopers().Lose("  ", Today));

        error.Field.ShouldBe("reason");
    }

    [Fact]
    public void Closing_a_deal_records_the_day_it_closed()
    {
        var deal = FiveDevelopers();

        deal.Lose("Budget frozen", Today);

        (deal.Stage, deal.ClosedOn, deal.LostReason).ShouldBe((DealStage.Lost, Today, "Budget frozen"));
    }

    [Fact]
    public void A_deal_needs_at_least_one_seat_and_a_positive_rate()
    {
        Should.Throw<FieldValidationException>(() =>
            Deal.Open(Guid.CreateVersion7(), DealKind.Expansion, "None", Guid.CreateVersion7(), seats: 0, "Developer", 4200m, Today))
            .Field.ShouldBe("seats");
        Should.Throw<FieldValidationException>(() =>
            Deal.Open(Guid.CreateVersion7(), DealKind.Expansion, "Free", Guid.CreateVersion7(), seats: 1, "Developer", 0m, Today))
            .Field.ShouldBe("monthlyRate");
    }

    [Fact]
    public void A_renewal_of_a_contract_billed_by_the_hour_has_no_value_yet_and_can_still_be_edited()
    {
        var contract = Contract.Create(Guid.CreateVersion7(), new DateOnly(2025, 1, 1), new DateOnly(2026, 4, 30), 30, "MSA-1");
        contract.AddRateLine("QA Analyst", BillingModel.Hourly, 18m, new DateOnly(2025, 1, 1), null);
        var renewal = Deal.OpenRenewal(contract, Guid.CreateVersion7(), Today, new Dictionary<Guid, int>());

        renewal.Describe("Renewal, revised", renewal.OwnerId, renewal.Seats, renewal.RoleTitle, renewal.MonthlyRate, renewal.ExpectedCloseDate);

        (renewal.MonthlyValue, renewal.Title).ShouldBe((0m, "Renewal, revised"));
    }

    [Fact]
    public void Moving_to_won_by_stage_is_reported_on_the_stage()
    {
        Should.Throw<FieldValidationException>(() => FiveDevelopers().MoveTo(DealStage.Won)).Field.ShouldBe("stage");
    }
}
