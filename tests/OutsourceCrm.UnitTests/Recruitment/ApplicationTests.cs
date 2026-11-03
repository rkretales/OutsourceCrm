using OutsourceCrm.Api.Features.Recruitment;
using OutsourceCrm.Api.Infrastructure;

namespace OutsourceCrm.UnitTests.Recruitment;

public sealed class ApplicationTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 10, 9, 0, 0, TimeSpan.Zero);

    private static HeadcountRequest OpenRequest(int positions = 2) =>
        HeadcountRequest.Raise(Guid.CreateVersion7(), "Customer Support Agent", positions, rateLineId: Guid.CreateVersion7(), dealId: null, Now);

    private static Application Sourced(HeadcountRequest request) => Application.Start(request, Guid.CreateVersion7(), Now);

    [Fact]
    public void An_application_moves_forward_and_may_skip_stages()
    {
        var application = Sourced(OpenRequest());

        application.MoveTo(ApplicationStage.SubmittedToClient, OpenRequest(), Now);

        application.Stage.ShouldBe(ApplicationStage.SubmittedToClient);
    }

    [Fact]
    public void An_application_never_moves_backwards()
    {
        var request = OpenRequest();
        var application = Sourced(request);
        application.MoveTo(ApplicationStage.InternalInterview, request, Now);

        Should.Throw<DomainException>(() => application.MoveTo(ApplicationStage.Screening, request, Now));
    }

    [Fact]
    public void Offer_needs_the_client_to_approve_the_candidate_first()
    {
        var request = OpenRequest();
        var application = Sourced(request);
        application.MoveTo(ApplicationStage.SubmittedToClient, request, Now);

        Should.Throw<DomainException>(() => application.MoveTo(ApplicationStage.Offer, request, Now));

        application.ApproveByClient(Now);
        application.MoveTo(ApplicationStage.Offer, request, Now);
        application.Stage.ShouldBe(ApplicationStage.Offer);
    }

    [Theory]
    [InlineData(ApplicationStage.Sourced)]
    [InlineData(ApplicationStage.InternalInterview)]
    public void A_client_can_approve_only_a_candidate_submitted_to_them(ApplicationStage stage)
    {
        var request = OpenRequest();
        var application = Sourced(request);
        if (stage != ApplicationStage.Sourced)
        {
            application.MoveTo(stage, request, Now);
        }

        Should.Throw<DomainException>(() => application.ApproveByClient(Now));
    }

    [Fact]
    public void A_client_decline_rejects_the_application_with_that_reason()
    {
        var request = OpenRequest();
        var application = Sourced(request);
        application.MoveTo(ApplicationStage.ClientInterview, request, Now);

        application.DeclineByClient(Now);

        (application.Stage, application.Reason).ShouldBe((ApplicationStage.Rejected, Application.DeclinedByClient));
    }

    [Fact]
    public void Offer_needs_a_request_with_a_rate()
    {
        var awaiting = HeadcountRequest.Raise(Guid.CreateVersion7(), "Customer Support Agent", 1, rateLineId: null, dealId: null, Now);
        var application = Sourced(awaiting);
        application.MoveTo(ApplicationStage.ClientInterview, awaiting, Now);
        application.ApproveByClient(Now);

        Should.Throw<DomainException>(() => application.MoveTo(ApplicationStage.Offer, awaiting, Now));
    }

    [Fact]
    public void Rejected_and_withdrawn_are_final_and_need_a_reason()
    {
        var request = OpenRequest();
        var application = Sourced(request);

        Should.Throw<FieldValidationException>(() => application.Reject(" ", Now)).Field.ShouldBe("reason");
        application.Withdraw("Took another job", Now);

        Should.Throw<DomainException>(() => application.MoveTo(ApplicationStage.Screening, request, Now));
        Should.Throw<DomainException>(() => application.Reject("Too late", Now));
    }

    [Fact]
    public void Hired_is_reached_only_by_hiring()
    {
        var request = OpenRequest();
        var application = Sourced(request);

        Should.Throw<DomainException>(() => application.MoveTo(ApplicationStage.Hired, request, Now));
    }

    [Fact]
    public void A_request_awaiting_a_contract_opens_once_it_has_a_rate()
    {
        var request = HeadcountRequest.Raise(Guid.CreateVersion7(), "Customer Support Agent", 1, rateLineId: null, dealId: null, Now);

        request.Status.ShouldBe(HeadcountRequestStatus.AwaitingContract);
        request.AttachRate(Guid.CreateVersion7());
        request.Status.ShouldBe(HeadcountRequestStatus.Open);
    }

    [Fact]
    public void A_request_is_filled_when_hires_reach_its_positions_and_reopens_after_a_no_show()
    {
        var request = OpenRequest(positions: 2);

        request.RecordHire();
        request.Status.ShouldBe(HeadcountRequestStatus.Open);
        request.RecordHire();
        request.Status.ShouldBe(HeadcountRequestStatus.Filled);
        Should.Throw<DomainException>(request.RecordHire);

        request.RecordNoShow();
        (request.Status, request.Hires).ShouldBe((HeadcountRequestStatus.Open, 1));
    }

    [Fact]
    public void A_cancelled_request_takes_no_more_applications()
    {
        var request = OpenRequest();
        request.Cancel();

        Should.Throw<DomainException>(() => Application.Start(request, Guid.CreateVersion7(), Now));
    }

    [Fact]
    public void Only_a_client_decline_shows_a_rejected_application_to_the_client()
    {
        var request = OpenRequest();
        var rejected = Sourced(request);
        rejected.Reject(Application.DeclinedByClient, Now);
        var declined = Sourced(request);
        declined.MoveTo(ApplicationStage.SubmittedToClient, request, Now);
        declined.DeclineByClient(Now);

        var visible = Application.VisibleToClient.Compile();
        (visible(rejected), visible(declined)).ShouldBe((false, true));
    }

    [Fact]
    public void No_offer_is_made_on_a_filled_request()
    {
        var request = OpenRequest(positions: 1);
        var application = Sourced(request);
        application.MoveTo(ApplicationStage.SubmittedToClient, request, Now);
        application.ApproveByClient(Now);
        request.RecordHire();

        Should.Throw<DomainException>(() => application.MoveTo(ApplicationStage.Offer, request, Now));
    }
}
