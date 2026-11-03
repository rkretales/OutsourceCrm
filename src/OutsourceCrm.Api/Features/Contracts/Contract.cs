using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Contracts;

public enum ContractStatus
{
    Upcoming,
    Active,
    Ended,
}

public enum BillingModel
{
    /// <summary>A monthly rate per seat, charged for each active deployment and prorated by calendar day (ADR 0005).</summary>
    PerSeatMonthly,

    /// <summary>An hourly rate charged on approved timesheet hours.</summary>
    Hourly,
}

/// <summary>The agreement between the company and a client: its dates, payment terms, renewal and rate card.</summary>
public sealed class Contract : ICompanyOwned, IClientOwned
{
    private readonly List<RateLine> _rateLines = [];

    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid ClientId { get; private set; }

    /// <summary>The company's own reference, such as "MSA-2026-014". Optional.</summary>
    public string? Reference { get; private set; }

    public DateOnly StartDate { get; private set; }

    /// <summary>The last day the contract covers. Null for an open-ended contract.</summary>
    public DateOnly? EndDate { get; private set; }

    public int PaymentTermsDays { get; private set; }
    public bool AutoRenew { get; private set; }
    public int RenewalTermMonths { get; private set; } = 12;

    public IReadOnlyCollection<RateLine> RateLines => _rateLines;

    private Contract() { }

    public static Contract Create(Guid clientId, DateOnly startDate, DateOnly? endDate, int paymentTermsDays, string? reference = null)
    {
        var contract = new Contract { Id = Guid.CreateVersion7(), ClientId = clientId };
        contract.ChangeTerms(startDate, endDate, paymentTermsDays, reference);
        return contract;
    }

    public void ChangeTerms(DateOnly startDate, DateOnly? endDate, int paymentTermsDays, string? reference)
    {
        if (endDate < startDate)
        {
            throw new FieldValidationException("endDate", ["The end date cannot be before the start date."]);
        }

        if (_rateLines.Any(l => l.EffectiveFrom < startDate || (endDate is { } end && (l.EffectiveTo > end || l.EffectiveFrom > end))))
        {
            throw new FieldValidationException("endDate", ["Some rate lines fall outside these dates. Change them first."]);
        }

        StartDate = startDate;
        EndDate = endDate;
        PaymentTermsDays = paymentTermsDays;
        Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
    }

    public void SetRenewal(bool autoRenew, int termMonths)
    {
        if (termMonths is < 1 or > 60)
        {
            throw new FieldValidationException("renewalTermMonths", ["The renewal term must be between 1 and 60 months."]);
        }

        AutoRenew = autoRenew;
        RenewalTermMonths = termMonths;
    }

    public ContractStatus StatusOn(DateOnly today) =>
        today < StartDate ? ContractStatus.Upcoming
        : EndDate is { } end && today > end ? ContractStatus.Ended
        : ContractStatus.Active;

    /// <summary>Adds a rate line. A role can have only one rate on any given day, and every line falls within the contract.</summary>
    public RateLine AddRateLine(string roleTitle, BillingModel model, decimal rate, DateOnly effectiveFrom, DateOnly? effectiveTo)
    {
        var line = new RateLine(Id, ClientId, roleTitle, model, rate, effectiveFrom, effectiveTo);
        EnsureFits(line, ignoring: null);
        _rateLines.Add(line);
        return line;
    }

    /// <summary>Sets the last day of a rate line, typically before adding the role's new rate from the next day.</summary>
    public void EndRateLine(Guid rateLineId, DateOnly lastDay)
    {
        var line = _rateLines.Single(l => l.Id == rateLineId);
        var ended = new RateLine(Id, ClientId, line.RoleTitle, line.BillingModel, line.Rate, line.EffectiveFrom, lastDay);
        EnsureFits(ended, ignoring: line);
        line.EndOn(lastDay);
    }

    /// <summary>
    /// Moves the end date forward by whole renewal terms until it covers <paramref name="today"/>. Returns
    /// whether it renewed. A contract is renewed the day after it ends, never on its last day.
    /// </summary>
    public bool RenewIfDue(DateOnly today)
    {
        if (!AutoRenew || EndDate is not { } end || today <= end)
        {
            return false;
        }

        while (end < today)
        {
            end = end.AddDays(1).AddMonths(RenewalTermMonths).AddDays(-1);
        }

        EndDate = end;
        return true;
    }

    /// <summary>The renewal window (30, 60 or 90 days) the contract's end date falls into, or null when it ends later or has ended.</summary>
    public int? RenewalWindowOn(DateOnly today)
    {
        if (EndDate is not { } end || today > end)
        {
            return null;
        }

        var daysLeft = end.DayNumber - today.DayNumber;
        return daysLeft switch
        {
            <= 30 => 30,
            <= 60 => 60,
            <= 90 => 90,
            _ => null,
        };
    }

    private void EnsureFits(RateLine line, RateLine? ignoring)
    {
        if (line.Rate <= 0)
        {
            throw new FieldValidationException("rate", ["The rate must be more than zero."]);
        }

        if (line.EffectiveTo < line.EffectiveFrom)
        {
            throw new FieldValidationException("effectiveTo", ["The last day cannot be before the first day."]);
        }

        if (line.EffectiveFrom < StartDate)
        {
            throw new FieldValidationException("effectiveFrom", ["A rate cannot start before the contract does."]);
        }

        // A line with no last day runs until the contract ends, so only an explicit last day can overrun it.
        if (EndDate is { } end && line.EffectiveTo > end)
        {
            throw new FieldValidationException("effectiveTo", ["A rate cannot run past the contract's end date."]);
        }

        var clash = _rateLines.FirstOrDefault(l => l != ignoring && l.IsSameRoleAs(line) && l.Overlaps(line));
        if (clash is not null)
        {
            throw new FieldValidationException("effectiveFrom",
                [$"{clash.RoleTitle} already has a rate from {clash.EffectiveFrom:yyyy-MM-dd}. End it the day before this one starts."]);
        }
    }
}

/// <summary>One role on a contract with its billing model and rate, valid from an effective date.</summary>
public sealed class RateLine : ICompanyOwned, IClientOwned
{
    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid ClientId { get; private set; }
    public Guid ContractId { get; private set; }
    public string RoleTitle { get; private set; } = "";
    public BillingModel BillingModel { get; private set; }
    public decimal Rate { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }

    private RateLine() { }

    internal RateLine(Guid contractId, Guid clientId, string roleTitle, BillingModel model, decimal rate, DateOnly from, DateOnly? to)
    {
        Id = Guid.CreateVersion7();
        ContractId = contractId;
        ClientId = clientId;
        RoleTitle = roleTitle.Trim();
        BillingModel = model;
        Rate = rate;
        EffectiveFrom = from;
        EffectiveTo = to;
    }

    internal bool IsSameRoleAs(RateLine other) => string.Equals(RoleTitle, other.RoleTitle, StringComparison.OrdinalIgnoreCase);

    internal bool Overlaps(RateLine other) =>
        EffectiveFrom <= (other.EffectiveTo ?? DateOnly.MaxValue) && other.EffectiveFrom <= (EffectiveTo ?? DateOnly.MaxValue);

    internal void EndOn(DateOnly lastDay) => EffectiveTo = lastDay;
}
