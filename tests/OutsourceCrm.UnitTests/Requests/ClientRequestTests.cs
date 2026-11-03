using OutsourceCrm.Api.Features.Requests;
using OutsourceCrm.Api.Infrastructure;

namespace OutsourceCrm.UnitTests.Requests;

public sealed class ClientRequestTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 9, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Rosa = Guid.CreateVersion7();
    private static readonly Guid Grace = Guid.CreateVersion7();

    private static ClientRequest Raised() =>
        ClientRequest.Raise(Guid.CreateVersion7(), "Laptop for the new starter", RequestCategory.General, RequestPriority.P3, "Can Jonah get a laptop?",
            new MessageAuthor(Rosa, FromCompany: false), Now);

    [Fact]
    public void A_request_starts_open_with_the_client_message()
    {
        var request = Raised();

        (request.Status, request.Messages.Count, request.History.Single().Status).ShouldBe((RequestStatus.Open, 1, RequestStatus.Open));
    }

    [Fact]
    public void Waiting_on_the_client_needs_a_public_reply_first()
    {
        var request = Raised();

        Should.Throw<DomainException>(() => request.MoveTo(RequestStatus.WaitingOnClient, Now.AddHours(1)));
        request.AddMessage(new MessageAuthor(Grace, FromCompany: true), "Which model do you prefer?", isInternalNote: false, Now.AddHours(1));
        request.MoveTo(RequestStatus.WaitingOnClient, Now.AddHours(1));

        request.Status.ShouldBe(RequestStatus.WaitingOnClient);
    }

    [Fact]
    public void An_internal_note_is_not_a_reply()
    {
        var request = Raised();
        request.AddMessage(new MessageAuthor(Grace, FromCompany: true), "Ask procurement first", isInternalNote: true, Now.AddMinutes(5));

        Should.Throw<DomainException>(() => request.MoveTo(RequestStatus.WaitingOnClient, Now.AddHours(1)));
        request.FirstPublicReplyAt.ShouldBeNull();
    }

    [Fact]
    public void A_client_reply_while_waiting_reopens_the_request()
    {
        var request = Raised();
        request.AddMessage(new MessageAuthor(Grace, FromCompany: true), "Which model?", isInternalNote: false, Now.AddHours(1));
        request.MoveTo(RequestStatus.WaitingOnClient, Now.AddHours(1));

        request.AddMessage(new MessageAuthor(Rosa, FromCompany: false), "The 14-inch one", isInternalNote: false, Now.AddHours(3));

        request.Status.ShouldBe(RequestStatus.Open);
        request.History.Select(h => h.Status).ShouldBe([RequestStatus.Open, RequestStatus.WaitingOnClient, RequestStatus.Open]);
    }

    [Fact]
    public void A_resolved_request_can_be_reopened_within_seven_days_and_closes_itself_after()
    {
        var request = Raised();
        request.MoveTo(RequestStatus.Resolved, Now.AddHours(2));

        request.MoveTo(RequestStatus.Open, Now.AddDays(6));
        request.MoveTo(RequestStatus.Resolved, Now.AddDays(6).AddHours(1));
        request.AutoCloseIfDue(Now.AddDays(13)).ShouldBeFalse();
        request.AutoCloseIfDue(Now.AddDays(13).AddHours(2)).ShouldBeTrue();

        request.Status.ShouldBe(RequestStatus.Closed);
    }

    [Fact]
    public void A_request_resolved_more_than_seven_days_ago_cannot_be_reopened()
    {
        var request = Raised();
        request.MoveTo(RequestStatus.Resolved, Now);

        Should.Throw<DomainException>(() => request.MoveTo(RequestStatus.Open, Now.AddDays(8)));
    }

    [Fact]
    public void A_closed_request_takes_no_more_messages()
    {
        var request = Raised();
        request.MoveTo(RequestStatus.Resolved, Now);
        request.MoveTo(RequestStatus.Closed, Now.AddHours(1));

        Should.Throw<DomainException>(() => request.AddMessage(new MessageAuthor(Rosa, FromCompany: false), "Thanks!", false, Now.AddHours(2)));
    }

    [Fact]
    public void A_client_cannot_write_an_internal_note()
    {
        Should.Throw<DomainException>(() => Raised().AddMessage(new MessageAuthor(Rosa, FromCompany: false), "Psst", isInternalNote: true, Now));
    }

    [Fact]
    public void The_first_public_reply_is_remembered_for_the_first_response_clock()
    {
        var request = Raised();

        request.AddMessage(new MessageAuthor(Grace, FromCompany: true), "On it", isInternalNote: false, Now.AddMinutes(40));
        request.AddMessage(new MessageAuthor(Grace, FromCompany: true), "Ordered", isInternalNote: false, Now.AddHours(5));

        request.FirstPublicReplyAt.ShouldBe(Now.AddMinutes(40));
    }

    [Fact]
    public void A_breach_is_recorded_once()
    {
        var request = Raised();

        request.RecordBreaches(resolutionBreachedAt: Now.AddHours(72), firstResponseBreachedAt: null);
        request.RecordBreaches(resolutionBreachedAt: Now.AddHours(99), firstResponseBreachedAt: null);

        request.ResolutionBreachedAt.ShouldBe(Now.AddHours(72));
    }

    [Fact]
    public void A_request_the_company_raises_needs_no_first_response()
    {
        var request = ClientRequest.Raise(Guid.CreateVersion7(), "Offboard Maya", RequestCategory.Offboarding, RequestPriority.P2, "Last day Friday",
            new MessageAuthor(Grace, FromCompany: true), Now);

        request.FirstPublicReplyAt.ShouldBe(Now);
    }

    [Fact]
    public void Seven_days_after_resolving_a_client_reply_finds_the_request_closed_even_before_the_watch_runs()
    {
        var request = Raised();
        request.MoveTo(RequestStatus.Resolved, Now.AddHours(1));

        var refused = Should.Throw<DomainException>(() =>
            request.AddMessage(new MessageAuthor(Rosa, FromCompany: false), "It broke again", isInternalNote: false, Now.AddHours(1).AddDays(7)));

        refused.Message.ShouldContain("closed");
        request.Status.ShouldBe(RequestStatus.Closed);
    }

    [Fact]
    public void A_resolved_request_keeps_the_priority_it_was_resolved_at()
    {
        var request = Raised();
        request.MoveTo(RequestStatus.Resolved, Now.AddHours(1));

        Should.Throw<DomainException>(() => request.ChangePriority(RequestPriority.P1));
    }

    [Fact]
    public void Breaches_are_recorded_at_the_moment_the_history_shows_the_target_was_passed()
    {
        var request = Raised();

        request.RecordBreachesAsOf(SlaTargets.For(RequestPriority.P3, []), Now.AddDays(5)).ShouldBeTrue();

        (request.FirstResponseBreachedAt, request.ResolutionBreachedAt).ShouldBe((Now.AddHours(8), Now.AddHours(72)));
    }
}
