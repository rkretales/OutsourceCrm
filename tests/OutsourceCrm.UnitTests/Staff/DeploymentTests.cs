using OutsourceCrm.Api.Features.Staff;
using OutsourceCrm.Api.Infrastructure;

namespace OutsourceCrm.UnitTests.Staff;

public sealed class DeploymentTests
{
    private static readonly DateOnly Today = new(2026, 3, 10);

    private static Deployment StartingOn(DateOnly start) =>
        Deployment.Plan(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), start, today: start.AddDays(-7));

    private static Deployment ActiveSince(DateOnly start)
    {
        var deployment = StartingOn(start);
        deployment.CatchUp(start);
        return deployment;
    }

    [Fact]
    public void A_deployment_becomes_active_on_its_start_date()
    {
        var deployment = StartingOn(Today);

        deployment.CatchUp(Today.AddDays(-1)).ShouldBeFalse();
        deployment.CatchUp(Today).ShouldBeTrue();

        deployment.Status.ShouldBe(DeploymentStatus.Active);
    }

    [Fact]
    public void Ending_records_the_last_day_and_reason_and_ends_after_that_day()
    {
        var deployment = ActiveSince(Today);

        deployment.End(Today.AddMonths(3), EndReason.Resigned, today: Today.AddMonths(2));
        deployment.Status.ShouldBe(DeploymentStatus.Active);
        deployment.CatchUp(Today.AddMonths(3).AddDays(1));

        (deployment.Status, deployment.EndDate, deployment.EndReason).ShouldBe((DeploymentStatus.Ended, Today.AddMonths(3), EndReason.Resigned));
    }

    [Fact]
    public void An_end_date_already_past_ends_the_deployment_at_once()
    {
        var deployment = ActiveSince(Today);

        deployment.End(Today.AddDays(5), EndReason.ClientEnded, today: Today.AddDays(9));

        deployment.Status.ShouldBe(DeploymentStatus.Ended);
    }

    [Fact]
    public void A_deployment_cannot_end_before_it_started()
    {
        var deployment = ActiveSince(Today);

        Should.Throw<FieldValidationException>(() => deployment.End(Today.AddDays(-1), EndReason.ClientEnded, Today)).Field.ShouldBe("endDate");
    }

    [Fact]
    public void Only_an_active_deployment_ends_and_only_a_pending_one_is_cancelled()
    {
        Should.Throw<DomainException>(() => StartingOn(Today).End(Today, EndReason.Terminated, Today.AddDays(-3)));
        Should.Throw<DomainException>(() => ActiveSince(Today).Cancel(Today.AddDays(1)));
    }

    [Fact]
    public void Days_on_the_bench_count_from_the_last_deployment_or_else_the_hire_date()
    {
        Bench.DaysOn(today: Today, hiredOn: Today.AddDays(-40), lastDeploymentEnded: Today.AddDays(-12)).ShouldBe(12);
        Bench.DaysOn(today: Today, hiredOn: Today.AddDays(-40), lastDeploymentEnded: null).ShouldBe(40);
    }

    [Fact]
    public void A_no_show_can_be_recorded_until_the_end_of_the_start_day()
    {
        Should.NotThrow(() => ActiveSince(Today).Cancel(Today));
        Should.Throw<DomainException>(() => ActiveSince(Today).Cancel(Today.AddDays(1)));
    }
}
