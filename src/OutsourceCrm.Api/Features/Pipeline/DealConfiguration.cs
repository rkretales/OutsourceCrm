using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Features.Clients;
using OutsourceCrm.Api.Features.Contracts;

namespace OutsourceCrm.Api.Features.Pipeline;

internal sealed class DealConfiguration : IEntityTypeConfiguration<Deal>
{
    public void Configure(EntityTypeBuilder<Deal> builder)
    {
        builder.Property(d => d.Title).HasMaxLength(200);
        builder.Property(d => d.Version).IsConcurrencyToken();
        builder.Property(d => d.RoleTitle).HasMaxLength(100);
        builder.Property(d => d.Kind).HasConversion<string>().HasMaxLength(16);
        builder.Property(d => d.Stage).HasConversion<string>().HasMaxLength(16);
        builder.Property(d => d.MonthlyRate).HasPrecision(18, 2);
        builder.Property(d => d.LostReason).HasMaxLength(500);
        builder.HasOne<Client>().WithMany().HasForeignKey(d => d.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(d => d.OwnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Contract>().WithMany().HasForeignKey(d => d.ContractId).OnDelete(DeleteBehavior.Restrict);
        // The board and forecast read open deals by stage; lists sort by expected close date.
        builder.HasIndex(d => new { d.CompanyId, d.Stage, d.ExpectedCloseDate });
        // One renewal deal per contract term, even when two API instances run the renewal job at once.
        builder.HasIndex(d => new { d.ContractId, d.RenewsEndDate }).IsUnique().HasFilter("kind = 'Renewal'");
    }
}
