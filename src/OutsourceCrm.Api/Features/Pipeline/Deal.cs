using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Pipeline;

public enum DealKind
{
    NewClient,
    Expansion,
    Renewal,
}

public enum DealStage
{
    Lead,
    Qualified,
    Proposal,
    Negotiation,
    Won,
    Lost,
}

/// <summary>A potential piece of business with a client or prospect, worth a monthly amount.</summary>
public sealed class Deal : ICompanyOwned, IClientOwned
{
    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid ClientId { get; private set; }
    public DealKind Kind { get; private set; }
    public string Title { get; private set; } = "";
    public DealStage Stage { get; private set; }

    /// <summary>The salesperson or account manager who owns the deal.</summary>
    public Guid OwnerId { get; private set; }

    public int Seats { get; private set; }
    public string RoleTitle { get; private set; } = "";

    /// <summary>The monthly rate per seat, in the company's currency.</summary>
    public decimal MonthlyRate { get; private set; }

    public DateOnly ExpectedCloseDate { get; private set; }
    public DateOnly? ClosedOn { get; private set; }
    public string? LostReason { get; private set; }

    /// <summary>The contract a renewal deal renews. Null for other kinds.</summary>
    public Guid? ContractId { get; private set; }

    public decimal MonthlyValue => Seats * MonthlyRate;

    /// <summary>The monthly value weighted by how likely the stage is to close: what the forecast adds up.</summary>
    public decimal WeightedValue => MonthlyValue * Probability(Stage);

    public bool IsOpen => Stage is not (DealStage.Won or DealStage.Lost);

    private Deal() { }

    public static Deal Open(
        Guid clientId, DealKind kind, string title, Guid ownerId, int seats, string roleTitle, decimal monthlyRate, DateOnly expectedCloseDate)
    {
        var deal = new Deal { Id = Guid.CreateVersion7(), ClientId = clientId, Kind = kind, Stage = DealStage.Lead };
        deal.Describe(title, ownerId, seats, roleTitle, monthlyRate, expectedCloseDate);
        return deal;
    }

    public void Describe(string title, Guid ownerId, int seats, string roleTitle, decimal monthlyRate, DateOnly expectedCloseDate)
    {
        EnsureOpen();
        if (seats < 1)
        {
            throw new FieldValidationException("seats", ["A deal needs at least one seat."]);
        }

        Title = Text.Required(title, "title");
        RoleTitle = Text.Required(roleTitle, "roleTitle");
        OwnerId = ownerId;
        Seats = seats;
        MonthlyRate = Money.Positive(monthlyRate, "monthlyRate");
        ExpectedCloseDate = expectedCloseDate;
    }

    /// <summary>Moves an open deal to another open stage, forwards or backwards.</summary>
    public void MoveTo(DealStage stage)
    {
        EnsureOpen();
        if (stage is DealStage.Won or DealStage.Lost)
        {
            throw new DomainException("Win or lose a deal with its own action, so the outcome is recorded.");
        }

        Stage = stage;
    }

    public void Win(DateOnly today)
    {
        EnsureOpen();
        Stage = DealStage.Won;
        ClosedOn = today;
    }

    public void Lose(string reason, DateOnly today)
    {
        EnsureOpen();
        LostReason = Text.Required(reason, "reason");
        Stage = DealStage.Lost;
        ClosedOn = today;
    }

    public static decimal Probability(DealStage stage) => stage switch
    {
        DealStage.Lead => 0.10m,
        DealStage.Qualified => 0.25m,
        DealStage.Proposal => 0.50m,
        DealStage.Negotiation => 0.75m,
        _ => 0m,
    };

    private void EnsureOpen()
    {
        if (!IsOpen)
        {
            throw new DomainException($"This deal is {Stage.ToString().ToLowerInvariant()}, and a closed deal cannot change.");
        }
    }
}
