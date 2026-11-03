using System.Globalization;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Invoicing;

/// <summary>The next invoice number for a company and year. Numbers are never reused, voided ones included.</summary>
public sealed class InvoiceNumberSequence
{
    public Guid CompanyId { get; private set; }
    public int Year { get; private set; }
    public int Next { get; private set; } = 1;
    public int Version { get; private set; }

    private InvoiceNumberSequence() { }

    public static InvoiceNumberSequence Start(Guid companyId, int year) => new() { CompanyId = companyId, Year = year };

    /// <summary>Takes the next number, INV-2026-0001 style. The version check stops two issues taking the same one.</summary>
    public string Take()
    {
        var number = string.Create(CultureInfo.InvariantCulture, $"INV-{Year}-{Next:D4}");
        Next++;
        Version++;
        return number;
    }
}

public static class InvoiceNumbers
{
    /// <summary>Takes the company's next number for <paramref name="year"/>, starting the year's sequence if needed. Saved with the caller's changes.</summary>
    public static async Task<string> NextAsync(CrmDbContext db, Guid companyId, int year, CancellationToken ct)
    {
        // A sequence added earlier in this unit of work, not saved yet, is shared by every issue before the save.
        var sequence = db.Set<InvoiceNumberSequence>().Local.SingleOrDefault(s => s.CompanyId == companyId && s.Year == year)
            ?? await db.Set<InvoiceNumberSequence>().SingleOrDefaultAsync(s => s.CompanyId == companyId && s.Year == year, ct);
        if (sequence is null)
        {
            sequence = InvoiceNumberSequence.Start(companyId, year);
            db.Add(sequence);
        }

        return sequence.Take();
    }
}
