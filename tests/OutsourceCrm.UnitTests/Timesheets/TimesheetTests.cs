using OutsourceCrm.Api.Features.Staff;
using OutsourceCrm.Api.Features.Timesheets;
using OutsourceCrm.Api.Infrastructure;

namespace OutsourceCrm.UnitTests.Timesheets;

public sealed class TimesheetTests
{
    private static readonly DateOnly Monday = new(2026, 3, 9);
    private static readonly DateTimeOffset Now = new(2026, 3, 16, 9, 0, 0, TimeSpan.Zero);

    private static readonly WorkPeriod WholeYear = new(new DateOnly(2026, 1, 1), null);

    /// <summary>Well after the week, so no day counts as still to come unless a test says so.</summary>
    private static readonly DateOnly Later = new(2026, 6, 1);

    private static Deployment Placed()
    {
        var deployment = Deployment.Plan(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), WholeYear.Start, today: WholeYear.Start);
        deployment.CatchUp(Later);
        return deployment;
    }

    private static Timesheet Week(WorkPeriod? period = null) =>
        Timesheet.Start(Guid.CreateVersion7(), Guid.CreateVersion7(), Monday, period ?? WholeYear, Later);

    private static decimal[] Days(params decimal[] hours) => hours;

    private static Timesheet Submitted()
    {
        var timesheet = Week();
        timesheet.SetHours(Days(8, 8, 8, 8, 8, 0, 0), WholeYear, Later);
        timesheet.Submit(Now, Placed());
        return timesheet;
    }

    [Fact]
    public void A_timesheet_covers_a_week_starting_on_a_monday()
    {
        Should.Throw<FieldValidationException>(() =>
            Timesheet.Start(Guid.CreateVersion7(), Guid.CreateVersion7(), Monday.AddDays(1), WholeYear, Later)).Field.ShouldBe("weekStart");
    }

    [Fact]
    public void Each_day_is_between_zero_and_twenty_four_hours()
    {
        var error = Should.Throw<FieldValidationException>(() => Week().SetHours(Days(8, 8, 25, 8, 8, 0, 0), WholeYear, Later));

        error.Field.ShouldBe("hours[2]");
    }

    [Fact]
    public void Days_outside_the_deployment_must_be_zero()
    {
        var startsWednesday = new WorkPeriod(Monday.AddDays(2), null);

        var error = Should.Throw<FieldValidationException>(() => Week(startsWednesday).SetHours(Days(8, 0, 8, 8, 8, 0, 0), startsWednesday, Later));

        error.Field.ShouldBe("hours[0]");
    }

    [Fact]
    public void A_long_week_is_accepted_with_a_warning()
    {
        var timesheet = Week();

        timesheet.SetHours(Days(11, 11, 11, 11, 11, 0, 0), WholeYear, Later);

        (timesheet.TotalHours, timesheet.IsLongWeek).ShouldBe((55m, true));
    }

    [Fact]
    public void Only_a_draft_can_be_edited_or_submitted()
    {
        var timesheet = Week();
        timesheet.SetHours(Days(8, 8, 8, 8, 8, 0, 0), WholeYear, Later);
        timesheet.Submit(Now, Placed());

        Should.Throw<DomainException>(() => timesheet.SetHours(Days(8, 8, 8, 8, 7, 0, 0), WholeYear, Later));
        Should.Throw<DomainException>(() => timesheet.Submit(Now, Placed()));
    }

    [Fact]
    public void A_rejection_needs_a_comment_and_returns_the_timesheet_for_editing()
    {
        var timesheet = Submitted();

        Should.Throw<FieldValidationException>(() => timesheet.Reject(" ", Now)).Field.ShouldBe("comment");
        timesheet.Reject("Wednesday was a public holiday", Now);
        timesheet.Reopen();

        (timesheet.Status, timesheet.RejectionComment).ShouldBe((TimesheetStatus.Draft, "Wednesday was a public holiday"));
    }

    [Fact]
    public void A_timesheet_left_submitted_past_the_deadline_is_deemed_approved()
    {
        var timesheet = Submitted();

        timesheet.DeemApproveIfDue(Now.AddDays(6), deemedApprovalDays: 7).ShouldBeFalse();
        timesheet.DeemApproveIfDue(Now.AddDays(7), deemedApprovalDays: 7).ShouldBeTrue();

        (timesheet.Status, timesheet.DeemedApproved).ShouldBe((TimesheetStatus.Approved, true));
    }

    [Fact]
    public void An_approved_timesheet_is_final()
    {
        var timesheet = Submitted();
        timesheet.Approve(Now);

        Should.Throw<DomainException>(() => timesheet.Reject("Too late", Now));
        Should.Throw<DomainException>(timesheet.Reopen);
    }

    [Fact]
    public void Days_still_to_come_have_no_hours_and_weeks_still_to_come_have_no_timesheet()
    {
        Should.Throw<FieldValidationException>(() => Week().SetHours(Days(8, 8, 8, 0, 0, 0, 0), WholeYear, today: Monday.AddDays(1)))
            .Field.ShouldBe("hours[2]");
        Should.Throw<FieldValidationException>(() =>
            Timesheet.Start(Guid.CreateVersion7(), Guid.CreateVersion7(), Monday, WholeYear, today: Monday.AddDays(-1))).Field.ShouldBe("weekStart");
    }

    [Fact]
    public void An_empty_week_is_not_sent()
    {
        Should.Throw<DomainException>(() => Week().Submit(Now, Placed()));
    }
}
