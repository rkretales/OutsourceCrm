using System.Linq.Expressions;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

/// <summary>Recruitment stages in order. An application only moves forward through them.</summary>
public enum ApplicationStage
{
    Sourced,
    Screening,
    InternalInterview,
    SubmittedToClient,
    ClientInterview,
    Offer,
    Hired,
    Rejected,
    Withdrawn,
}

/// <summary>One candidate's progress through the recruitment stages for one headcount request.</summary>
public sealed class Application : ICompanyOwned, IClientOwned
{
    public const string DeclinedByClient = "Declined by client";
    public const string RequestCancelled = "Request cancelled";
    public const string NoShow = "No-show";

    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }

    /// <summary>The request's client: the client can see the application once it is submitted to them.</summary>
    public Guid ClientId { get; private set; }

    public Guid HeadcountRequestId { get; private set; }
    public Guid CandidateId { get; private set; }
    public ApplicationStage Stage { get; private set; }

    /// <summary>Why it was rejected or withdrawn.</summary>
    public string? Reason { get; private set; }

    public DateTimeOffset? ClientApprovedAt { get; private set; }

    /// <summary>When the client declined the candidate. A flag of its own, so no internal reason text can make an application visible to the client.</summary>
    public DateTimeOffset? ClientDeclinedAt { get; private set; }
    public DateTimeOffset StageChangedAt { get; private set; }
    public int Version { get; private set; }

    public bool IsOpen => Stage is not (ApplicationStage.Hired or ApplicationStage.Rejected or ApplicationStage.Withdrawn);

    /// <summary>At Offer or Hired: a candidate can hold only one such application at a time.</summary>
    public bool IsCommitted => Stage is ApplicationStage.Offer or ApplicationStage.Hired;

    /// <summary>
    /// What the client sees: applications submitted to them (from SubmittedToClient to Hired) and the ones they declined.
    /// Never an application before SubmittedToClient (SPEC §4).
    /// </summary>
    public static readonly Expression<Func<Application, bool>> VisibleToClient = a =>
        a.Stage == ApplicationStage.SubmittedToClient || a.Stage == ApplicationStage.ClientInterview
        || a.Stage == ApplicationStage.Offer || a.Stage == ApplicationStage.Hired || a.ClientDeclinedAt != null;

    private Application() { }

    public static Application Start(HeadcountRequest request, Guid candidateId, DateTimeOffset now)
    {
        request.EnsureTakesApplications();
        return new Application
        {
            Id = Guid.CreateVersion7(),
            ClientId = request.ClientId,
            HeadcountRequestId = request.Id,
            CandidateId = candidateId,
            Stage = ApplicationStage.Sourced,
            StageChangedAt = now,
        };
    }

    /// <summary>Moves forward to a later stage, possibly skipping some. Offer needs the client's approval and a request with a rate.</summary>
    public void MoveTo(ApplicationStage stage, HeadcountRequest request, DateTimeOffset now)
    {
        EnsureOpen();
        if (stage is ApplicationStage.Hired or ApplicationStage.Rejected or ApplicationStage.Withdrawn)
        {
            throw new DomainException("Hire, reject or withdraw an application with its own action.");
        }

        if (stage <= Stage)
        {
            throw new DomainException($"An application only moves forward; this one is already at {Stage}.");
        }

        if (stage == ApplicationStage.Offer)
        {
            if (request.Status != HeadcountRequestStatus.Open)
            {
                throw new DomainException(request.Status == HeadcountRequestStatus.AwaitingContract
                    ? "The request has no rate yet. Add the role to the client's contract before making an offer."
                    : $"The request is {request.Status.ToString().ToLowerInvariant()}, so no more offers can be made on it.");
            }

            if (ClientApprovedAt is null)
            {
                throw new DomainException("The client has to approve the candidate before an offer.");
            }
        }

        Stage = stage;
        StageChangedAt = now;
        Version++;
    }

    public void ApproveByClient(DateTimeOffset now)
    {
        EnsureOpen();
        if (Stage is not (ApplicationStage.SubmittedToClient or ApplicationStage.ClientInterview))
        {
            throw new DomainException("A client can approve a candidate only once they have been submitted to the client.");
        }

        ClientApprovedAt = now;
        Version++;
    }

    public void DeclineByClient(DateTimeOffset now)
    {
        if (Stage is not (ApplicationStage.SubmittedToClient or ApplicationStage.ClientInterview))
        {
            throw new DomainException("A client can decline a candidate only once they have been submitted to the client.");
        }

        Close(ApplicationStage.Rejected, DeclinedByClient, now);
        ClientDeclinedAt = now;
    }

    public void Reject(string reason, DateTimeOffset now) => Close(ApplicationStage.Rejected, reason, now);

    public void Withdraw(string reason, DateTimeOffset now) => Close(ApplicationStage.Withdrawn, reason, now);

    /// <summary>Marks the application hired. The caller records the hire on the request and creates the deployment.</summary>
    public void Hire(DateTimeOffset now)
    {
        EnsureOpen();
        if (Stage != ApplicationStage.Offer)
        {
            throw new DomainException("Only a candidate who has been made an offer can be hired.");
        }

        Stage = ApplicationStage.Hired;
        StageChangedAt = now;
        Version++;
    }

    /// <summary>A hire who never started: the application ends as withdrawn.</summary>
    public void MarkNoShow(DateTimeOffset now)
    {
        if (Stage != ApplicationStage.Hired)
        {
            throw new DomainException("Only a hire can be a no-show.");
        }

        Stage = ApplicationStage.Withdrawn;
        Reason = NoShow;
        StageChangedAt = now;
        Version++;
    }

    private void Close(ApplicationStage stage, string reason, DateTimeOffset now)
    {
        EnsureOpen();
        Reason = Text.Required(reason, "reason");
        Stage = stage;
        StageChangedAt = now;
        Version++;
    }

    private void EnsureOpen()
    {
        if (!IsOpen)
        {
            throw new DomainException($"This application is {Stage.ToString().ToLowerInvariant()}, and a closed application cannot change.");
        }
    }
}
