using System.Linq.Expressions;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Staff;

public enum DeploymentStatus
{
    Pending,
    Active,
    Ended,
    Cancelled,
}

/// <summary>Why a deployment ended. Resigned and Terminated count towards attrition.</summary>
public enum EndReason
{
    Resigned,
    Terminated,
    ClientEnded,
    ContractEnded,
    Redeployed,
}

/// <summary>The days a deployment covers, both ends included; timesheet hours outside them must be zero.</summary>
public sealed record WorkPeriod(DateOnly Start, DateOnly? End)
{
    public bool Covers(DateOnly day) => day >= Start && (End is not { } end || day <= end);
}

/// <summary>A staff member working for a client under a rate line, from a start date to an optional end date.</summary>
public sealed class Deployment : ICompanyOwned, IClientOwned
{
    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid ClientId { get; private set; }
    public Guid StaffMemberId { get; private set; }
    public Guid RateLineId { get; private set; }

    /// <summary>The request and application a hire came from, so a no-show can reopen the position.</summary>
    public Guid? HeadcountRequestId { get; private set; }

    public Guid? ApplicationId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public DeploymentStatus Status { get; private set; }

    /// <summary>Set when the end is decided; the deployment stays Active until the day after <see cref="EndDate"/>.</summary>
    public EndReason? EndReason { get; private set; }

    public int Version { get; private set; }

    public WorkPeriod Period => new(StartDate, EndDate);

    /// <summary>Pending or Active: the staff member is committed to this client.</summary>
    public bool IsCurrent => Status is DeploymentStatus.Pending or DeploymentStatus.Active;

    /// <summary><see cref="IsCurrent"/> as a query filter. The unique index on current deployments spells the same rule in SQL.</summary>
    public static readonly Expression<Func<Deployment, bool>> Current = d => d.Status == DeploymentStatus.Pending || d.Status == DeploymentStatus.Active;

    /// <summary>Deployments <see cref="CatchUp"/> would change today, so the calendar job loads only those.</summary>
    public static Expression<Func<Deployment, bool>> DueForCatchUp(DateOnly today) => d =>
        (d.Status == DeploymentStatus.Pending && d.StartDate <= today) || (d.Status == DeploymentStatus.Active && d.EndDate != null && d.EndDate < today);

    private Deployment() { }

    public static Deployment Plan(
        Guid staffMemberId, Guid clientId, Guid rateLineId, DateOnly startDate, DateOnly today, Guid? headcountRequestId = null,
        Guid? applicationId = null)
    {
        if (startDate < today)
        {
            throw new FieldValidationException("startDate", ["A deployment cannot start in the past."]);
        }

        return new Deployment
        {
            Id = Guid.CreateVersion7(),
            StaffMemberId = staffMemberId,
            ClientId = clientId,
            RateLineId = rateLineId,
            HeadcountRequestId = headcountRequestId,
            ApplicationId = applicationId,
            StartDate = startDate,
            Status = DeploymentStatus.Pending,
        };
    }

    /// <summary>
    /// Brings the status up to date with the calendar: Pending becomes Active on the start date, and Active becomes
    /// Ended the day after a decided end date. Returns whether anything changed.
    /// </summary>
    public bool CatchUp(DateOnly today)
    {
        var before = Status;
        if (Status == DeploymentStatus.Pending && today >= StartDate)
        {
            Status = DeploymentStatus.Active;
        }

        if (Status == DeploymentStatus.Active && EndDate is { } end && today > end)
        {
            Status = DeploymentStatus.Ended;
        }

        if (Status == before)
        {
            return false;
        }

        Version++;
        return true;
    }

    /// <summary>Decides the last day of an active deployment and why it ends. A last day already past ends it at once.</summary>
    public void End(DateOnly lastDay, EndReason reason, DateOnly today)
    {
        if (Status != DeploymentStatus.Active)
        {
            throw new DomainException(Status == DeploymentStatus.Pending
                ? "This deployment has not started. Cancel it instead."
                : $"This deployment is already {Status.ToString().ToLowerInvariant()}.");
        }

        if (EndDate is not null)
        {
            throw new DomainException("This deployment already has a last day.");
        }

        if (lastDay < StartDate)
        {
            throw new FieldValidationException("endDate", ["The last day cannot be before the deployment started."]);
        }

        EndDate = lastDay;
        EndReason = reason;
        Version++;
        CatchUp(today);
    }

    /// <summary>
    /// Calls off a deployment that has not started, such as a hire who never turned up. Allowed until the end of the
    /// start date, even though the calendar job has already made it Active that morning.
    /// </summary>
    public void Cancel(DateOnly today)
    {
        var notStarted = Status == DeploymentStatus.Pending || (Status == DeploymentStatus.Active && today == StartDate && EndDate is null);
        if (!notStarted || today > StartDate)
        {
            throw new DomainException("Only a deployment that has not started can be cancelled. End an active one instead.");
        }

        Status = DeploymentStatus.Cancelled;
        Version++;
    }
}
