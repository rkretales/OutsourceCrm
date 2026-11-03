using OutsourceCrm.Api.Features.Requests;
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
    private readonly List<ContractSlaTarget> _slaTargets = [];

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

    /// <summary>
    /// The day after the end date the terms set. Renewals count whole terms from here, so a contract keeps
    /// to its original day of the month instead of drifting each time a short month caps it.
    /// </summary>
    public DateOnly? RenewalAnchor { get; private set; }

    /// <summary>Goes up with every change, including to the rate card, so concurrent edits (and the renewal job) cannot overwrite each other.</summary>
    public int Version { get; private set; }

    public IReadOnlyCollection<RateLine> RateLines => _rateLines;

    /// <summary>SLA targets this contract sets in place of the defaults, per priority (none for most contracts).</summary>
    public IReadOnlyList<SlaOverride> SlaOverrides => [.. _slaTargets.Select(t => new SlaOverride(t.Priority, t.FirstResponseHours, t.ResolutionHours))];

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

        if (_rateLines.Any(l => l.EffectiveFrom < startDate))
        {
            throw new FieldValidationException("startDate", ["Some rates start before this date. Change them first."]);
        }

        if (endDate is { } end && _rateLines.Any(l => l.EffectiveTo > end || l.EffectiveFrom > end))
        {
            throw new FieldValidationException("endDate", ["Some rates run past this date. Change them first."]);
        }

        StartDate = startDate;
        EndDate = endDate;
        RenewalAnchor = endDate?.AddDays(1);
        PaymentTermsDays = paymentTermsDays;
        Reference = Text.OrNull(reference);
        Version++;
    }

    public void SetRenewal(bool autoRenew, int termMonths)
    {
        if (termMonths is < 1 or > 60)
        {
            throw new FieldValidationException("renewalTermMonths", ["The renewal term must be between 1 and 60 months."]);
        }

        AutoRenew = autoRenew;
        RenewalTermMonths = termMonths;
        Version++;
    }

    /// <summary>Replaces the contract's SLA targets. Each priority at most once; resolution never sooner than first response.</summary>
    public void SetSlaOverrides(IReadOnlyList<SlaOverride> overrides)
    {
        if (overrides.Select(o => o.Priority).Distinct().Count() != overrides.Count)
        {
            throw new FieldValidationException("slaOverrides", ["Set each priority at most once."]);
        }

        if (overrides.Any(o => o.FirstResponseHours is < 1 or > 720 || o.ResolutionHours is < 1 or > 2160 || o.ResolutionHours < o.FirstResponseHours))
        {
            throw new FieldValidationException("slaOverrides", ["Hours are whole numbers above zero, and resolution is no sooner than first response."]);
        }

        _slaTargets.Clear();
        _slaTargets.AddRange(overrides.Select(o => new ContractSlaTarget(o.Priority, o.FirstResponseHours, o.ResolutionHours)));
        Version++;
    }

    /// <summary>An auto-renewing contract past its end date is still active: the renewal job has yet to extend it.</summary>
    public ContractStatus StatusOn(DateOnly today) =>
        today < StartDate ? ContractStatus.Upcoming
        : EndDate is { } end && today > end && !AutoRenew ? ContractStatus.Ended
        : ContractStatus.Active;

    /// <summary>An ended contract's rates have been billed, so its rate card no longer changes.</summary>
    public void EnsureRateCardOpenOn(DateOnly today)
    {
        if (StatusOn(today) == ContractStatus.Ended)
        {
            throw new DomainException("This contract has ended, so its rate card is kept as it was.");
        }
    }

    /// <summary>Adds a rate line. A role can have only one rate on any given day, and every line falls within the contract.</summary>
    public RateLine AddRateLine(string roleTitle, BillingModel model, decimal rate, DateOnly effectiveFrom, DateOnly? effectiveTo)
    {
        var line = new RateLine(Id, ClientId, roleTitle, model, rate, effectiveFrom, effectiveTo);
        EnsureFits(line, ignoring: null);
        _rateLines.Add(line);
        Version++;
        return line;
    }

    /// <summary>
    /// Sets the last day of a rate line, typically before adding the role's new rate from the next day.
    /// Null removes the last day, so the rate runs with the contract again.
    /// </summary>
    public void SetRateLineLastDay(Guid rateLineId, DateOnly? lastDay)
    {
        var line = _rateLines.Single(l => l.Id == rateLineId);
        var changed = new RateLine(Id, ClientId, line.RoleTitle, line.BillingModel, line.Rate, line.EffectiveFrom, lastDay);
        EnsureFits(changed, ignoring: line);
        line.EndOn(lastDay);
        Version++;
    }

    /// <summary>
    /// Moves the end date forward by whole renewal terms until it covers <paramref name="today"/>. Returns
    /// whether it renewed. A contract is renewed the day after it ends, never on its last day.
    /// </summary>
    public bool RenewIfDue(DateOnly today)
    {
        if (!AutoRenew || EndDate is not { } end || today <= end || RenewalAnchor is not { } anchor)
        {
            return false;
        }

        var months = 0;
        while (end < today)
        {
            months += RenewalTermMonths;
            end = LastDayOfTerm(anchor, months);
        }

        EndDate = end;
        Version++;
        return true;
    }

    /// <summary>
    /// Extends the contract by one renewal term, as a won renewal deal does. Counted from the anchor like
    /// automatic renewals, so the contract keeps its day of the month.
    /// </summary>
    public void ExtendByOneTerm()
    {
        if (EndDate is not { } end || RenewalAnchor is not { } anchor)
        {
            throw new DomainException("An open-ended contract has no end date to extend.");
        }

        var months = RenewalTermMonths;
        while (LastDayOfTerm(anchor, months) <= end)
        {
            months += RenewalTermMonths;
        }

        EndDate = LastDayOfTerm(anchor, months);
        Version++;
    }

    /// <summary>
    /// The day before the anchor moved on by whole months. When that month is too short for the anchor's day
    /// (a 30th in February), the term ends on the month's last day instead.
    /// </summary>
    private static DateOnly LastDayOfTerm(DateOnly anchor, int months)
    {
        var next = anchor.AddMonths(months);
        return next.Day < anchor.Day ? next : next.AddDays(-1);
    }

    private void EnsureFits(RateLine line, RateLine? ignoring)
    {
        Money.Positive(line.Rate, "rate");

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
        RoleTitle = Text.Required(roleTitle, "roleTitle");
        BillingModel = model;
        Rate = rate;
        EffectiveFrom = from;
        EffectiveTo = to;
    }

    public bool IsEffectiveOn(DateOnly day) => EffectiveFrom <= day && (EffectiveTo ?? DateOnly.MaxValue) >= day;

    internal bool IsSameRoleAs(RateLine other) => string.Equals(RoleTitle, other.RoleTitle, StringComparison.OrdinalIgnoreCase);

    internal bool Overlaps(RateLine other) =>
        EffectiveFrom <= (other.EffectiveTo ?? DateOnly.MaxValue) && other.EffectiveFrom <= (EffectiveTo ?? DateOnly.MaxValue);

    internal void EndOn(DateOnly? lastDay) => EffectiveTo = lastDay;
}

/// <summary>A contract's SLA targets for one priority; stored with the contract.</summary>
public sealed class ContractSlaTarget(RequestPriority priority, int firstResponseHours, int resolutionHours)
{
    public RequestPriority Priority { get; private set; } = priority;
    public int FirstResponseHours { get; private set; } = firstResponseHours;
    public int ResolutionHours { get; private set; } = resolutionHours;
}
