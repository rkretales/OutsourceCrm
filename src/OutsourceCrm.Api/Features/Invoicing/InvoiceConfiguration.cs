using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OutsourceCrm.Api.Features.Clients;
using OutsourceCrm.Api.Features.Contracts;

namespace OutsourceCrm.Api.Features.Invoicing;

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.Property(i => i.Status).HasConversion<string>().HasMaxLength(16);
        builder.Property(i => i.Number).HasMaxLength(20);
        builder.Property(i => i.TaxRatePercent).HasPrecision(5, 2);
        builder.Property(i => i.Subtotal).HasPrecision(18, 2);
        builder.Property(i => i.Tax).HasPrecision(18, 2);
        builder.Property(i => i.Total).HasPrecision(18, 2);
        builder.Property(i => i.Version).IsConcurrencyToken();
        builder.Ignore(i => i.BillingMonth);
        builder.Ignore(i => i.HasManualLines);
        builder.HasOne<Client>().WithMany().HasForeignKey(i => i.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Contract>().WithMany().HasForeignKey(i => i.ContractId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(i => new { i.CompanyId, i.Number }).IsUnique();
        // One draft per contract and month: the invoice run rebuilds it rather than adding another.
        builder.HasIndex(i => new { i.ContractId, i.Month }).IsUnique().HasFilter("status = 'Draft'");

        builder.OwnsMany(i => i.Lines, line =>
        {
            line.ToTable("invoice_lines");
            line.WithOwner().HasForeignKey("InvoiceId");
            line.HasKey(l => l.Id);
            line.Property(l => l.Id).ValueGeneratedNever();
            line.Property(l => l.Kind).HasConversion<string>().HasMaxLength(16);
            line.Property(l => l.Description).HasMaxLength(300);
            line.Property(l => l.Quantity).HasPrecision(18, 2);
            line.Property(l => l.UnitPrice).HasPrecision(18, 2);
            line.Property(l => l.Amount).HasPrecision(18, 2);
            // Seat-months already billed are looked up by deployment and month.
            line.HasIndex(l => new { l.DeploymentId, l.BilledMonth });
        });
        builder.Navigation(i => i.Lines).HasField("_lines");
    }
}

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
        var number = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"INV-{Year}-{Next:D4}");
        Next++;
        Version++;
        return number;
    }
}

public static class InvoiceNumbers
{
    /// <summary>Takes the company's next number for <paramref name="year"/>, starting the year's sequence if needed. Saved with the caller's changes.</summary>
    public static async Task<string> NextAsync(Infrastructure.Persistence.CrmDbContext db, Guid companyId, int year, CancellationToken ct)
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

internal sealed class InvoiceNumberSequenceConfiguration : IEntityTypeConfiguration<InvoiceNumberSequence>
{
    public void Configure(EntityTypeBuilder<InvoiceNumberSequence> builder)
    {
        builder.HasKey(s => new { s.CompanyId, s.Year });
        builder.Property(s => s.Version).IsConcurrencyToken();
    }
}
