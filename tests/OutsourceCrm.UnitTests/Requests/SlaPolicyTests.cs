using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Features.Requests;

namespace OutsourceCrm.UnitTests.Requests;

public sealed class SlaPolicyTests
{
    private static readonly Guid ClientId = Guid.CreateVersion7();

    private static Contract WithP2Resolution(DateOnly start, DateOnly end, int p2ResolutionHours)
    {
        var contract = Contract.Create(ClientId, start, end, paymentTermsDays: 30);
        contract.SetSlaOverrides([new SlaOverride(RequestPriority.P2, FirstResponseHours: 4, ResolutionHours: p2ResolutionHours)]);
        return contract;
    }

    [Fact]
    public void A_request_keeps_the_targets_of_the_contract_in_force_the_day_it_was_raised()
    {
        var ended = WithP2Resolution(new DateOnly(2026, 1, 1), new DateOnly(2026, 11, 10), p2ResolutionHours: 48);

        SlaPolicy.OverridesOn([ended], raisedOn: new DateOnly(2026, 11, 8))
            .ShouldHaveSingleItem().ResolutionHours.ShouldBe(48);
    }

    [Fact]
    public void A_request_raised_after_the_contract_ended_uses_the_default_targets()
    {
        var ended = WithP2Resolution(new DateOnly(2026, 1, 1), new DateOnly(2026, 11, 10), p2ResolutionHours: 48);

        SlaPolicy.OverridesOn([ended], raisedOn: new DateOnly(2026, 11, 11)).ShouldBeEmpty();
    }

    [Fact]
    public void When_contracts_overlap_the_most_recently_started_one_sets_the_targets()
    {
        var older = WithP2Resolution(new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), p2ResolutionHours: 48);
        var newer = WithP2Resolution(new DateOnly(2026, 6, 1), new DateOnly(2027, 5, 31), p2ResolutionHours: 12);

        SlaPolicy.OverridesOn([older, newer], raisedOn: new DateOnly(2026, 7, 1))
            .ShouldHaveSingleItem().ResolutionHours.ShouldBe(12);
    }
}
