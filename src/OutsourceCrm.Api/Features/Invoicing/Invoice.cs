using System.Globalization;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Invoicing;

public enum InvoiceStatus
{
    Draft,
    Issued,
    Paid,
    Void,
}

public enum InvoiceLineKind
{
    /// <summary>A per-seat deployment's share of the month.</summary>
    Seat,

    /// <summary>Approved hours on an hourly rate.</summary>
    Hours,

    /// <summary>Added by hand; survives rebuilds of the draft.</summary>
    Manual,
}

/// <summary>A line before it belongs to an invoice: what the invoice run works out.</summary>
public sealed record InvoiceLineDraft(
    InvoiceLineKind Kind, string Description, decimal Quantity, decimal UnitPrice, decimal Amount, Guid? DeploymentId, DateOnly? BilledMonth);

public sealed class InvoiceLine
{
    public Guid Id { get; private set; }
    public InvoiceLineKind Kind { get; private set; }
    public string Description { get; private set; } = "";
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Amount { get; private set; }

    /// <summary>For seat lines: the deployment and month billed, so a month is never billed twice for one person.</summary>
    public Guid? DeploymentId { get; private set; }

    public DateOnly? BilledMonth { get; private set; }

    private InvoiceLine() { }

    internal static InvoiceLine From(InvoiceLineDraft draft) => new()
    {
        Id = Guid.CreateVersion7(),
        Kind = draft.Kind,
        Description = draft.Description,
        Quantity = draft.Quantity,
        UnitPrice = draft.UnitPrice,
        Amount = draft.Amount,
        DeploymentId = draft.DeploymentId,
        BilledMonth = draft.BilledMonth,
    };
}

/// <summary>What a client is billed for one contract and one month. A draft until issued; immutable after.</summary>
public sealed class Invoice : ICompanyOwned, IClientOwned
{
    private readonly List<InvoiceLine> _lines = [];

    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid ClientId { get; private set; }
    public Guid ContractId { get; private set; }

    /// <summary>The first day of the month billed.</summary>
    public DateOnly Month { get; private set; }

    public InvoiceStatus Status { get; private set; }

    /// <summary>INV-2026-0001: assigned on issue, per company and year, never reused.</summary>
    public string? Number { get; private set; }

    public DateOnly? IssuedOn { get; private set; }
    public DateOnly? DueOn { get; private set; }
    public DateOnly? PaidOn { get; private set; }
    public decimal TaxRatePercent { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal Tax { get; private set; }
    public decimal Total { get; private set; }

    /// <summary>What the person issuing should know, such as hours in the month still waiting for approval.</summary>
    public string[] Warnings { get; private set; } = [];

    public int Version { get; private set; }

    public IReadOnlyCollection<InvoiceLine> Lines => _lines;

    public BillingMonth BillingMonth => BillingMonth.Of(Month);

    private Invoice() { }

    public static Invoice Draft(Guid contractId, Guid clientId, BillingMonth month, decimal taxRatePercent) => new()
    {
        Id = Guid.CreateVersion7(),
        ContractId = contractId,
        ClientId = clientId,
        Month = month.First,
        Status = InvoiceStatus.Draft,
        TaxRatePercent = taxRatePercent,
    };

    /// <summary>
    /// Replaces the lines the invoice run works out. Manual lines stay. The company's tax rate is taken again, so a
    /// rate changed since the draft was first built applies to it.
    /// </summary>
    public void ReplaceGeneratedLines(IEnumerable<InvoiceLineDraft> lines, IEnumerable<string> warnings, decimal? taxRatePercent = null)
    {
        EnsureDraft();
        TaxRatePercent = taxRatePercent ?? TaxRatePercent;
        _lines.RemoveAll(l => l.Kind != InvoiceLineKind.Manual);
        _lines.AddRange(lines.Select(InvoiceLine.From));
        Warnings = [.. warnings];
        Recalculate();
    }

    private const decimal MaxQuantity = 1_000_000m;

    public InvoiceLine AddManualLine(string description, decimal quantity, decimal unitPrice)
    {
        EnsureDraft();
        // Credit notes are out of scope (SPEC §1), so a manual line only ever adds to the invoice.
        if (quantity <= 0 || decimal.Round(quantity, 2) != quantity || quantity >= MaxQuantity)
        {
            throw new FieldValidationException("quantity", ["Enter a quantity above zero with at most two decimal places."]);
        }

        Money.NonNegative(unitPrice, "unitPrice");
        var amount = Money.NonNegative(Proration.Round(quantity * unitPrice), "unitPrice");
        var line = InvoiceLine.From(new InvoiceLineDraft(
            InvoiceLineKind.Manual, Text.Required(description, "description"), quantity, unitPrice, amount, null, null));
        _lines.Add(line);
        Recalculate();
        return line;
    }

    /// <summary>Removes a line added by hand. Returns false when the invoice has no such line.</summary>
    public bool RemoveManualLine(Guid lineId)
    {
        EnsureDraft();
        if (_lines.SingleOrDefault(l => l.Id == lineId) is not { } line)
        {
            return false;
        }

        if (line.Kind != InvoiceLineKind.Manual)
        {
            throw new DomainException("Only lines added by hand can be removed. Other lines come from deployments and hours.");
        }

        _lines.Remove(line);
        Recalculate();
        return true;
    }

    public bool HasManualLines => _lines.Any(l => l.Kind == InvoiceLineKind.Manual);

    public void Issue(string number, DateOnly issuedOn, int paymentTermsDays)
    {
        EnsureDraft();
        if (Total <= 0)
        {
            throw new DomainException("An invoice that totals nothing cannot be issued.");
        }

        Number = number;
        IssuedOn = issuedOn;
        DueOn = issuedOn.AddDays(paymentTermsDays);
        Status = InvoiceStatus.Issued;
        Version++;
    }

    /// <summary>Cancels an issued invoice. Its number is never reused; its hours and seat-months can be billed again.</summary>
    public void Void()
    {
        if (Status != InvoiceStatus.Issued)
        {
            throw new DomainException(Status == InvoiceStatus.Paid ? "A paid invoice cannot be voided." : "Only an issued invoice can be voided.");
        }

        Status = InvoiceStatus.Void;
        Version++;
    }

    public void MarkPaid(DateOnly paidOn, DateOnly today)
    {
        if (paidOn > today)
        {
            throw new FieldValidationException("paidOn", ["The payment date cannot be in the future."]);
        }

        if (Status != InvoiceStatus.Issued)
        {
            throw new DomainException("Only an issued invoice can be paid.");
        }

        if (paidOn < IssuedOn)
        {
            throw new FieldValidationException("paidOn", ["The payment date cannot be before the invoice was issued."]);
        }

        PaidOn = paidOn;
        Status = InvoiceStatus.Paid;
        Version++;
    }

    public bool IsOverdueOn(DateOnly today) => Status == InvoiceStatus.Issued && DueOn is { } due && today > due;

    private void Recalculate()
    {
        Subtotal = _lines.Sum(l => l.Amount);
        Tax = Proration.Tax(Subtotal, TaxRatePercent);
        Total = Subtotal + Tax;
        Version++;
    }

    private void EnsureDraft()
    {
        if (Status != InvoiceStatus.Draft)
        {
            throw new DomainException(string.Create(CultureInfo.InvariantCulture, $"This invoice is {Status.ToString().ToLowerInvariant()}; only a draft can change."));
        }
    }
}
