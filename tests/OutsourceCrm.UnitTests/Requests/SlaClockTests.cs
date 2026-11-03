using OutsourceCrm.Api.Features.Requests;

namespace OutsourceCrm.UnitTests.Requests;

public sealed class SlaClockTests
{
    private static readonly DateTimeOffset Created = new(2026, 3, 9, 9, 0, 0, TimeSpan.Zero);

    private static readonly SlaTarget FourHours = new(TimeSpan.FromHours(4));

    private static StatusChange At(double hours, RequestStatus status) => new(status, Created.AddHours(hours));

    private static IReadOnlyList<StatusChange> History(params StatusChange[] changes) => [new(RequestStatus.Open, Created), .. changes];

    [Fact]
    public void The_clock_runs_around_the_clock_from_creation()
    {
        var reading = SlaClock.Resolution(History(), now: Created.AddHours(3), FourHours);

        (reading.Elapsed, reading.State).ShouldBe((TimeSpan.FromHours(3), SlaState.OnTrack));
    }

    [Fact]
    public void Eighty_percent_elapsed_is_at_risk_and_past_the_target_is_breached()
    {
        SlaClock.Resolution(History(), Created.AddHours(3.2), FourHours).State.ShouldBe(SlaState.AtRisk);
        SlaClock.Resolution(History(), Created.AddHours(4), FourHours).State.ShouldBe(SlaState.AtRisk);
        SlaClock.Resolution(History(), Created.AddHours(4.01), FourHours).State.ShouldBe(SlaState.Breached);
    }

    [Fact]
    public void Waiting_on_the_client_pauses_the_clock()
    {
        var history = History(At(1, RequestStatus.WaitingOnClient), At(25, RequestStatus.Open));

        var reading = SlaClock.Resolution(history, now: Created.AddHours(26), FourHours);

        reading.Elapsed.ShouldBe(TimeSpan.FromHours(2));
    }

    [Fact]
    public void Resolving_stops_the_clock_and_reopening_resumes_it()
    {
        var resolved = History(At(2, RequestStatus.Resolved));
        SlaClock.Resolution(resolved, Created.AddHours(30), FourHours).ShouldBe(new SlaReading(TimeSpan.FromHours(2), SlaState.Met, null));

        var reopened = History(At(2, RequestStatus.Resolved), At(30, RequestStatus.Open));
        SlaClock.Resolution(reopened, Created.AddHours(32.5), FourHours).State.ShouldBe(SlaState.Breached);
    }

    [Fact]
    public void A_target_missed_before_resolving_stays_missed()
    {
        SlaClock.Resolution(History(At(5, RequestStatus.Resolved)), Created.AddHours(6), FourHours).State.ShouldBe(SlaState.Missed);
    }

    [Fact]
    public void The_first_response_clock_stops_at_the_first_public_reply()
    {
        var reading = SlaClock.FirstResponse(History(), firstPublicReply: Created.AddHours(0.5), now: Created.AddHours(9), new SlaTarget(TimeSpan.FromHours(1)));

        (reading.Elapsed, reading.State).ShouldBe((TimeSpan.FromMinutes(30), SlaState.Met));
    }

    [Fact]
    public void The_moment_of_a_breach_is_worked_out_from_the_history_not_when_it_was_noticed()
    {
        var history = History(At(1, RequestStatus.WaitingOnClient), At(10, RequestStatus.Open));

        var reading = SlaClock.Resolution(history, now: Created.AddHours(48), FourHours);

        // One hour before waiting, then three more after the client replied at hour 10.
        reading.BreachedAt.ShouldBe(Created.AddHours(13));
    }

    [Theory]
    [InlineData(RequestPriority.P1, 1, 8)]
    [InlineData(RequestPriority.P2, 4, 24)]
    [InlineData(RequestPriority.P3, 8, 72)]
    [InlineData(RequestPriority.P4, 24, 120)]
    public void Default_targets_follow_the_priority(RequestPriority priority, int firstResponseHours, int resolutionHours)
    {
        var targets = SlaTargets.For(priority, overrides: []);

        (targets.FirstResponse.Duration, targets.Resolution.Duration).ShouldBe((TimeSpan.FromHours(firstResponseHours), TimeSpan.FromHours(resolutionHours)));
    }

    [Fact]
    public void A_contract_can_override_the_targets_for_a_priority()
    {
        var targets = SlaTargets.For(RequestPriority.P2, overrides: [new SlaOverride(RequestPriority.P2, FirstResponseHours: 2, ResolutionHours: 12)]);

        (targets.FirstResponse.Duration, targets.Resolution.Duration).ShouldBe((TimeSpan.FromHours(2), TimeSpan.FromHours(12)));
    }

    [Fact]
    public void Resolving_without_a_reply_stops_the_first_response_clock()
    {
        var reading = SlaClock.FirstResponse(History(At(0.5, RequestStatus.Resolved)), firstPublicReply: null, now: Created.AddHours(30),
            new SlaTarget(TimeSpan.FromHours(1)));

        (reading.Elapsed, reading.State).ShouldBe((TimeSpan.FromMinutes(30), SlaState.Met));
    }
}
