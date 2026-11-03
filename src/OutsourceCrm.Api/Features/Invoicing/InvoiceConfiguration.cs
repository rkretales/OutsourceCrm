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

internal sealed class InvoiceNumberSequenceConfiguration : IEntityTypeConfiguration<InvoiceNumberSequence>
{
    public void Configure(EntityTypeBuilder<InvoiceNumberSequence> builder)
    {
        builder.HasKey(s => new { s.CompanyId, s.Year });
        builder.Property(s => s.Version).IsConcurrencyToken();
    }
}
