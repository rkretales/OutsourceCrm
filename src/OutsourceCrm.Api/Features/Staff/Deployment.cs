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
    public int Version { get; private set; }

    /// <summary>Pending or Active: the staff member is committed to this client.</summary>
    public bool IsCurrent => Status is DeploymentStatus.Pending or DeploymentStatus.Active;

    /// <summary><see cref="IsCurrent"/> as a query filter. The unique index on current deployments spells the same rule in SQL.</summary>
    public static readonly Expression<Func<Deployment, bool>> Current = d => d.Status == DeploymentStatus.Pending || d.Status == DeploymentStatus.Active;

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

    /// <summary>Calls off a deployment that has not started, such as a hire who never turned up on their first day.</summary>
    public void Cancel(DateOnly today)
    {
        if (Status != DeploymentStatus.Pending || today > StartDate)
        {
            throw new DomainException("Only a deployment that has not started can be cancelled. End an active one instead.");
        }

        Status = DeploymentStatus.Cancelled;
        Version++;
    }
}
