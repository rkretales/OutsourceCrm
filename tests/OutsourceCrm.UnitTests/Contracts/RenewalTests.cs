using OutsourceCrm.Api.Features.Contracts;

namespace OutsourceCrm.UnitTests.Contracts;

public sealed class RenewalTests
{
    private static Contract EndingOn(DateOnly end, bool autoRenew, int termMonths = 12)
    {
        var contract = Contract.Create(Guid.CreateVersion7(), new DateOnly(2025, 1, 1), end, paymentTermsDays: 30);
        contract.SetRenewal(autoRenew, termMonths);
        return contract;
    }

    [Fact]
    public void An_auto_renewing_contract_extends_by_its_term_once_its_end_date_has_passed()
    {
        var contract = EndingOn(new DateOnly(2025, 12, 31), autoRenew: true);

        var renewed = contract.RenewIfDue(new DateOnly(2026, 1, 1));

        renewed.ShouldBeTrue();
        contract.EndDate.ShouldBe(new DateOnly(2026, 12, 31));
    }

    [Fact]
    public void A_contract_is_not_renewed_on_its_last_day()
    {
        var contract = EndingOn(new DateOnly(2025, 12, 31), autoRenew: true);

        contract.RenewIfDue(new DateOnly(2025, 12, 31)).ShouldBeFalse();
        contract.EndDate.ShouldBe(new DateOnly(2025, 12, 31));
    }

    [Fact]
    public void A_contract_missed_for_several_terms_catches_up_in_one_run()
    {
        var contract = EndingOn(new DateOnly(2025, 3, 31), autoRenew: true, termMonths: 3);

        contract.RenewIfDue(new DateOnly(2025, 11, 15));

        contract.EndDate.ShouldBe(new DateOnly(2025, 12, 31));
    }

    [Fact]
    public void A_contract_without_auto_renew_simply_ends()
    {
        var contract = EndingOn(new DateOnly(2025, 12, 31), autoRenew: false);

        contract.RenewIfDue(new DateOnly(2026, 2, 1)).ShouldBeFalse();
        contract.EndDate.ShouldBe(new DateOnly(2025, 12, 31));
    }

    [Fact]
    public void Monthly_renewals_keep_to_the_original_day_and_use_the_last_day_of_short_months()
    {
        var contract = EndingOn(new DateOnly(2027, 1, 29), autoRenew: true, termMonths: 1);

        var ends = new List<DateOnly>();
        foreach (var today in new DateOnly[] { new(2027, 1, 30), new(2027, 3, 1), new(2027, 3, 30) })
        {
            contract.RenewIfDue(today);
            ends.Add(contract.EndDate!.Value);
        }

        ends.ShouldBe([new(2027, 2, 28), new(2027, 3, 29), new(2027, 4, 29)]);
    }

    [Fact]
    public void A_contract_ending_at_month_end_renews_to_month_ends()
    {
        var contract = EndingOn(new DateOnly(2026, 12, 31), autoRenew: true, termMonths: 1);

        contract.RenewIfDue(new DateOnly(2027, 1, 1));
        contract.RenewIfDue(new DateOnly(2027, 2, 1));

        contract.EndDate.ShouldBe(new DateOnly(2027, 2, 28));
    }

    [Fact]
    public void An_auto_renewing_contract_past_its_end_date_stays_active_until_the_job_renews_it()
    {
        EndingOn(new DateOnly(2025, 12, 31), autoRenew: true).StatusOn(new DateOnly(2026, 1, 1)).ShouldBe(ContractStatus.Active);
    }

    [Fact]
    public void A_won_renewal_extends_the_contract_by_one_term_from_its_original_day()
    {
        var contract = EndingOn(new DateOnly(2027, 1, 30), autoRenew: false, termMonths: 1);

        contract.ExtendByOneTerm();
        contract.ExtendByOneTerm();

        contract.EndDate.ShouldBe(new DateOnly(2027, 3, 30));
    }
}
