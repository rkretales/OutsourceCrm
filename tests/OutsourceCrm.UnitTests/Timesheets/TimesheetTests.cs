using OutsourceCrm.Api.Features.Timesheets;
using OutsourceCrm.Api.Infrastructure;

namespace OutsourceCrm.UnitTests.Timesheets;

public sealed class TimesheetTests
{
    private static readonly DateOnly Monday = new(2026, 3, 9);
    private static readonly DateTimeOffset Now = new(2026, 3, 16, 9, 0, 0, TimeSpan.Zero);

    private static readonly WorkPeriod WholeYear = new(new DateOnly(2026, 1, 1), null);

    private static Timesheet Week(WorkPeriod? period = null) =>
        Timesheet.Start(Guid.CreateVersion7(), Guid.CreateVersion7(), Monday, period ?? WholeYear);

    private static decimal[] Days(params decimal[] hours) => hours;

    [Fact]
    public void A_timesheet_covers_a_week_starting_on_a_monday()
    {
        Should.Throw<FieldValidationException>(() =>
            Timesheet.Start(Guid.CreateVersion7(), Guid.CreateVersion7(), Monday.AddDays(1), WholeYear)).Field.ShouldBe("weekStart");
    }

    [Fact]
    public void Each_day_is_between_zero_and_twenty_four_hours()
    {
        var error = Should.Throw<FieldValidationException>(() => Week().SetHours(Days(8, 8, 25, 8, 8, 0, 0), WholeYear));

        error.Field.ShouldBe("hours[2]");
    }

    [Fact]
    public void Days_outside_the_deployment_must_be_zero()
    {
        var startsWednesday = new WorkPeriod(Monday.AddDays(2), null);

        var error = Should.Throw<FieldValidationException>(() => Week(startsWednesday).SetHours(Days(8, 0, 8, 8, 8, 0, 0), startsWednesday));

        error.Field.ShouldBe("hours[0]");
    }

    [Fact]
    public void A_long_week_is_accepted_with_a_warning()
    {
        var timesheet = Week();

        timesheet.SetHours(Days(11, 11, 11, 11, 11, 0, 0), WholeYear);

        (timesheet.TotalHours, timesheet.IsLongWeek).ShouldBe((55m, true));
    }

    [Fact]
    public void Only_a_draft_can_be_edited_or_submitted()
    {
        var timesheet = Week();
        timesheet.SetHours(Days(8, 8, 8, 8, 8, 0, 0), WholeYear);
        timesheet.Submit(Now);

        Should.Throw<DomainException>(() => timesheet.SetHours(Days(8, 8, 8, 8, 7, 0, 0), WholeYear));
        Should.Throw<DomainException>(() => timesheet.Submit(Now));
    }

    [Fact]
    public void A_rejection_needs_a_comment_and_returns_the_timesheet_for_editing()
    {
        var timesheet = Week();
        timesheet.Submit(Now);

        Should.Throw<FieldValidationException>(() => timesheet.Reject(" ", Now)).Field.ShouldBe("comment");
        timesheet.Reject("Wednesday was a public holiday", Now);
        timesheet.Reopen();

        (timesheet.Status, timesheet.RejectionComment).ShouldBe((TimesheetStatus.Draft, "Wednesday was a public holiday"));
    }

    [Fact]
    public void A_timesheet_left_submitted_past_the_deadline_is_deemed_approved()
    {
        var timesheet = Week();
        timesheet.Submit(Now);

        timesheet.DeemApproveIfDue(Now.AddDays(6), deemedApprovalDays: 7).ShouldBeFalse();
        timesheet.DeemApproveIfDue(Now.AddDays(7), deemedApprovalDays: 7).ShouldBeTrue();

        (timesheet.Status, timesheet.DeemedApproved).ShouldBe((TimesheetStatus.Approved, true));
    }

    [Fact]
    public void An_approved_timesheet_is_final()
    {
        var timesheet = Week();
        timesheet.Submit(Now);
        timesheet.Approve(Now);

        Should.Throw<DomainException>(() => timesheet.Reject("Too late", Now));
        Should.Throw<DomainException>(timesheet.Reopen);
    }
}
