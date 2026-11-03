using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Features.Pipeline;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

public enum HeadcountRequestStatus
{
    /// <summary>No active contract has a rate for the role yet, so no application can reach Offer.</summary>
    AwaitingContract,
    Open,
    Filled,
    Cancelled,
}

/// <summary>A client's request for a number of people in one role: what recruitment works to fill.</summary>
public sealed class HeadcountRequest : ICompanyOwned, IClientOwned
{
    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid ClientId { get; private set; }

    /// <summary>The won deal that asked for these people, if one did.</summary>
    public Guid? DealId { get; private set; }

    /// <summary>For a replacement: the ending deployment whose seat this request fills again, adding no seats.</summary>
    public Guid? ReplacesDeploymentId { get; private set; }

    public string RoleTitle { get; private set; } = "";
    public int Positions { get; private set; }

    /// <summary>People hired against the request, not counting no-shows.</summary>
    public int Hires { get; private set; }

    /// <summary>The rate the hires will be billed at. Null while the request awaits a contract.</summary>
    public Guid? RateLineId { get; private set; }

    public HeadcountRequestStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Goes up with every change, so two hires for the last position cannot both succeed.</summary>
    public int Version { get; private set; }

    public bool IsLive => Status is HeadcountRequestStatus.AwaitingContract or HeadcountRequestStatus.Open;

    private HeadcountRequest() { }

    /// <summary>Raises a request, open when the client's rate card already covers the role, otherwise awaiting a contract.</summary>
    public static HeadcountRequest Raise(Guid clientId, string roleTitle, int positions, Guid? rateLineId, Guid? dealId, DateTimeOffset now)
    {
        if (positions < 1)
        {
            throw new FieldValidationException("positions", ["Ask for at least one person."]);
        }

        return new HeadcountRequest
        {
            Id = Guid.CreateVersion7(),
            ClientId = clientId,
            DealId = dealId,
            RoleTitle = Text.Required(roleTitle, "roleTitle"),
            Positions = positions,
            RateLineId = rateLineId,
            Status = rateLineId is null ? HeadcountRequestStatus.AwaitingContract : HeadcountRequestStatus.Open,
            CreatedAt = now,
        };
    }

    /// <summary>The request a won new-client or expansion deal creates.</summary>
    public static HeadcountRequest ForWonDeal(Deal deal, RateLine? rateLine, DateTimeOffset now) =>
        Raise(deal.ClientId, deal.RoleTitle, deal.Seats, rateLine?.Id, deal.Id, now);

    /// <summary>One person to take over an ending deployment's seat, on the client's current rate for the role.</summary>
    public static HeadcountRequest ForReplacement(Guid clientId, string roleTitle, Guid deploymentId, Guid? rateLineId, DateTimeOffset now)
    {
        var request = Raise(clientId, roleTitle, positions: 1, rateLineId, dealId: null, now);
        request.ReplacesDeploymentId = deploymentId;
        return request;
    }

    /// <summary>Gives a request awaiting a contract the rate its hires will be billed at, which opens it.</summary>
    public void AttachRate(Guid rateLineId)
    {
        if (Status != HeadcountRequestStatus.AwaitingContract)
        {
            return;
        }

        RateLineId = rateLineId;
        Status = HeadcountRequestStatus.Open;
        Version++;
    }

    public void EnsureTakesApplications()
    {
        if (!IsLive)
        {
            throw new DomainException($"This request is {Status.ToString().ToLowerInvariant()}, so it takes no more applications.");
        }
    }

    public void RecordHire()
    {
        if (Status != HeadcountRequestStatus.Open)
        {
            throw new DomainException(Status == HeadcountRequestStatus.Filled
                ? "Every position on this request is filled."
                : "Only an open request can hire.");
        }

        Hires++;
        if (Hires == Positions)
        {
            Status = HeadcountRequestStatus.Filled;
        }

        Version++;
    }

    /// <summary>A hire who never started frees their position again.</summary>
    public void RecordNoShow()
    {
        Hires = Math.Max(Hires - 1, 0);
        if (Status == HeadcountRequestStatus.Filled)
        {
            Status = HeadcountRequestStatus.Open;
        }

        Version++;
    }

    public void Cancel()
    {
        if (!IsLive)
        {
            throw new DomainException($"This request is already {Status.ToString().ToLowerInvariant()}.");
        }

        Status = HeadcountRequestStatus.Cancelled;
        Version++;
    }
}
