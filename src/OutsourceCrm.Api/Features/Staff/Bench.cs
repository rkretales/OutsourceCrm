namespace OutsourceCrm.Api.Features.Staff;

/// <summary>Staff members with no pending or active deployment, available to place.</summary>
public static class Bench
{
    /// <summary>Days on the bench count from the end of the last deployment, or from the hire date when there has been none.</summary>
    public static int DaysOn(DateOnly today, DateOnly hiredOn, DateOnly? lastDeploymentEnded) =>
        today.DayNumber - (lastDeploymentEnded ?? hiredOn).DayNumber;
}
