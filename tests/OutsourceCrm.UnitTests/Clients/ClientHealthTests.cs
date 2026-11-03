using OutsourceCrm.Api.Features.Clients;

namespace OutsourceCrm.UnitTests.Clients;

public sealed class ClientHealthTests
{
    private static readonly HealthSignals Calm = new(SlaBreaches30Days: 0, InvoicesOverdue: 0, InvoicesOverdueOver30Days: 0, AttritionExits90Days: 0,
        ContractEndingWithoutRenewalDeal: false);

    [Fact]
    public void A_client_with_nothing_wrong_is_green()
    {
        var health = ClientHealth.Assess(Calm);

        (health.Colour, health.Reasons.Count).ShouldBe((HealthColour.Green, 0));
    }

    [Theory]
    [InlineData(1, 0, 0, 0, false, HealthColour.Amber)]
    [InlineData(0, 1, 0, 0, false, HealthColour.Amber)]
    [InlineData(0, 0, 0, 1, false, HealthColour.Amber)]
    [InlineData(0, 0, 0, 0, true, HealthColour.Amber)]
    [InlineData(2, 0, 0, 0, false, HealthColour.Red)]
    [InlineData(0, 1, 1, 0, false, HealthColour.Red)]
    [InlineData(0, 0, 0, 2, false, HealthColour.Red)]
    public void The_colour_follows_the_rules(int breaches, int overdue, int overdueOver30, int exits, bool ending, HealthColour expected)
    {
        var health = ClientHealth.Assess(new HealthSignals(breaches, overdue, overdueOver30, exits, ending));

        health.Colour.ShouldBe(expected);
    }

    [Fact]
    public void Every_reason_is_listed_with_the_colour()
    {
        var health = ClientHealth.Assess(Calm with { SlaBreaches30Days = 1, ContractEndingWithoutRenewalDeal = true });

        health.Reasons.ShouldBe(["1 SLA breach in the last 30 days", "The contract ends within 60 days and has no open renewal deal"]);
    }

    [Fact]
    public void An_override_wins_until_it_expires_after_thirty_days()
    {
        var set = new DateTimeOffset(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);
        var manual = new HealthOverride(HealthColour.Green, "Escalation handled on a call with their COO", set);
        var red = Calm with { SlaBreaches30Days = 3 };

        ClientHealth.Assess(red, manual, now: set.AddDays(29)).ShouldBe(
            new HealthAssessment(HealthColour.Green, ["Set by hand: Escalation handled on a call with their COO"], IsOverridden: true));
        ClientHealth.Assess(red, manual, now: set.AddDays(30).AddMinutes(1)).Colour.ShouldBe(HealthColour.Red);
    }
}
