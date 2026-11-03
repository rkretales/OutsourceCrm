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

    [Theory]
    [InlineData("2026-03-31", 30)] // last day
    [InlineData("2026-03-01", 30)] // 30 days left
    [InlineData("2026-02-28", 60)] // 31 days left
    [InlineData("2026-01-30", 60)] // 60 days left
    [InlineData("2026-01-29", 90)] // 61 days left
    [InlineData("2025-12-31", 90)] // 90 days left
    [InlineData("2025-12-30", null)] // 91 days left
    [InlineData("2026-04-01", null)] // already ended
    public void A_contract_ending_within_90_days_falls_into_the_30_60_or_90_day_window(string today, int? expectedWindow)
    {
        var contract = EndingOn(new DateOnly(2026, 3, 31), autoRenew: false);

        contract.RenewalWindowOn(DateOnly.Parse(today, System.Globalization.CultureInfo.InvariantCulture)).ShouldBe(expectedWindow);
    }
}
