using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OutsourceCrm.Api.Features.Clients;

namespace OutsourceCrm.Api.Features.Contracts;

internal sealed class ContractConfiguration : IEntityTypeConfiguration<Contract>
{
    public void Configure(EntityTypeBuilder<Contract> builder)
    {
        builder.Property(c => c.Reference).HasMaxLength(100);
        builder.Property(c => c.Version).IsConcurrencyToken();
        builder.HasOne<Client>().WithMany().HasForeignKey(c => c.ClientId).OnDelete(DeleteBehavior.Restrict);
        // Renewals-due and the auto-renew job look contracts up by end date.
        builder.HasIndex(c => new { c.CompanyId, c.EndDate });

        builder.HasMany(c => c.RateLines).WithOne().HasForeignKey(l => l.ContractId).OnDelete(DeleteBehavior.Cascade);
        builder.Ignore(c => c.SlaOverrides);
        builder.OwnsMany<ContractSlaTarget>("_slaTargets", target =>
        {
            target.ToJson("sla_targets");
            target.Property(t => t.Priority).HasConversion<string>();
        });
        builder.Navigation(c => c.RateLines).HasField("_rateLines");
    }
}

internal sealed class RateLineConfiguration : IEntityTypeConfiguration<RateLine>
{
    public void Configure(EntityTypeBuilder<RateLine> builder)
    {
        // Ids are made in the domain, so a line added to a loaded contract is an insert, not an update.
        builder.Property(l => l.Id).ValueGeneratedNever();
        builder.Property(l => l.RoleTitle).HasMaxLength(100);
        builder.Property(l => l.BillingModel).HasConversion<string>().HasMaxLength(16);
        builder.Property(l => l.Rate).HasPrecision(18, 2);
        builder.HasOne<Client>().WithMany().HasForeignKey(l => l.ClientId).OnDelete(DeleteBehavior.Restrict);
    }
}
