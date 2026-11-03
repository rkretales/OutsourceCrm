using System.Globalization;
using System.Linq.Expressions;
using OutsourceCrm.Api.Features.Contracts;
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

    /// <summary>
    /// The contract end date a renewal deal was opened for. Unlike the expected close date, nobody edits it, so
    /// the renewal job can tell that a contract already has its deal for this term.
    /// </summary>
    public DateOnly? RenewsEndDate { get; private set; }

    /// <summary>Goes up with every change, so two people closing the same deal at once cannot both succeed.</summary>
    public int Version { get; private set; }

    public decimal MonthlyValue => Seats * MonthlyRate;

    /// <summary>The monthly value weighted by how likely the stage is to close: what the forecast adds up.</summary>
    public decimal WeightedValue => decimal.Round(MonthlyValue * Probability(Stage), 2);

    public bool IsOpen => Stage is not (DealStage.Won or DealStage.Lost);

    /// <summary><see cref="IsOpen"/> as a query filter, so lists and the forecast agree with the domain on what an open deal is.</summary>
    public static readonly Expression<Func<Deal, bool>> OpenFilter = d => d.Stage != DealStage.Won && d.Stage != DealStage.Lost;

    public static readonly Expression<Func<Deal, bool>> ClosedFilter = d => d.Stage == DealStage.Won || d.Stage == DealStage.Lost;

    public static readonly DealStage[] OpenStages = [DealStage.Lead, DealStage.Qualified, DealStage.Proposal, DealStage.Negotiation];

    /// <summary>The share of the value the forecast counts, as a whole percentage.</summary>
    public int ProbabilityPercent => (int)(Probability(Stage) * 100);

    private Deal() { }

    public static Deal Open(
        Guid clientId, DealKind kind, string title, Guid ownerId, int seats, string roleTitle, decimal monthlyRate, DateOnly expectedCloseDate)
    {
        var deal = new Deal { Id = Guid.CreateVersion7(), ClientId = clientId, Kind = kind, Stage = DealStage.Lead };
        deal.Describe(title, ownerId, seats, roleTitle, monthlyRate, expectedCloseDate);
        return deal;
    }

    /// <summary>
    /// The renewal deal for a contract, expected to close on its end date and owned by the client's account manager.
    /// Its value is what the contract bills each month now: the seats filled on each per-seat rate, at that rate.
    /// With no one placed yet it falls back to one seat of each per-seat role, and an hourly-only contract has no
    /// value yet (zero).
    /// </summary>
    public static Deal OpenRenewal(Contract contract, Guid ownerId, DateOnly today, IReadOnlyDictionary<Guid, int> seatsByRateLine)
    {
        var end = contract.EndDate ?? throw new InvalidOperationException("An open-ended contract has nothing to renew.");
        var perSeat = contract.RateLines.Where(l => l.BillingModel == BillingModel.PerSeatMonthly && l.IsEffectiveOn(today)).ToList();
        var filled = perSeat.Select(l => (Line: l, Seats: seatsByRateLine.GetValueOrDefault(l.Id))).Where(x => x.Seats > 0).ToList();
        var basis = filled.Count > 0 ? filled : [.. perSeat.Select(l => (Line: l, Seats: 1))];
        var seats = basis.Sum(x => x.Seats);
        var roles = basis.Select(x => x.Line.RoleTitle).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return new Deal
        {
            Id = Guid.CreateVersion7(),
            ClientId = contract.ClientId,
            ContractId = contract.Id,
            RenewsEndDate = end,
            Kind = DealKind.Renewal,
            Stage = DealStage.Lead,
            Title = string.Create(CultureInfo.InvariantCulture, $"Renewal of {contract.Reference ?? "contract"} ending {end:d MMM yyyy}"),
            OwnerId = ownerId,
            Seats = Math.Max(seats, 1),
            RoleTitle = roles.Count == 1 ? roles[0] : "All roles on the contract",
            // A blended rate, so seats x rate is what the contract bills each month.
            MonthlyRate = seats == 0 ? 0m : decimal.Round(basis.Sum(x => x.Line.Rate * x.Seats) / seats, 2),
            ExpectedCloseDate = end,
        };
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
        // A renewal's value may not be known (an hourly-only contract), so it alone may be zero.
        MonthlyRate = Kind == DealKind.Renewal ? Money.NonNegative(monthlyRate, "monthlyRate") : Money.Positive(monthlyRate, "monthlyRate");
        ExpectedCloseDate = expectedCloseDate;
        Version++;
    }

    /// <summary>Moves an open deal to another open stage, forwards or backwards.</summary>
    public void MoveTo(DealStage stage)
    {
        EnsureOpen();
        if (stage is DealStage.Won or DealStage.Lost)
        {
            throw new FieldValidationException("stage", ["Win or lose a deal with its own action, so the outcome is recorded."]);
        }

        Stage = stage;
        Version++;
    }

    public void Win(DateOnly today)
    {
        EnsureOpen();
        Stage = DealStage.Won;
        ClosedOn = today;
        Version++;
    }

    /// <summary>Closes an open renewal deal as won because its contract renewed automatically.</summary>
    public void CloseAsRenewed(DateOnly today)
    {
        if (Kind == DealKind.Renewal && IsOpen)
        {
            Win(today);
        }
    }

    public void Lose(string reason, DateOnly today)
    {
        EnsureOpen();
        LostReason = Text.Required(reason, "reason");
        Stage = DealStage.Lost;
        ClosedOn = today;
        Version++;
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
