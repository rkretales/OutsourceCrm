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

    public string RoleTitle { get; private set; } = "";
    public int Positions { get; private set; }

    /// <summary>The rate the hires will be billed at. Null while the request awaits a contract.</summary>
    public Guid? RateLineId { get; private set; }

    public HeadcountRequestStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private HeadcountRequest() { }

    /// <summary>The request a won new-client or expansion deal creates, open on <paramref name="rateLine"/> when the rate card covers the role.</summary>
    public static HeadcountRequest ForWonDeal(Deal deal, RateLine? rateLine, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(),
        ClientId = deal.ClientId,
        DealId = deal.Id,
        RoleTitle = Text.Required(deal.RoleTitle, "roleTitle"),
        Positions = deal.Seats,
        RateLineId = rateLine?.Id,
        Status = rateLine is null ? HeadcountRequestStatus.AwaitingContract : HeadcountRequestStatus.Open,
        CreatedAt = now,
    };
}
