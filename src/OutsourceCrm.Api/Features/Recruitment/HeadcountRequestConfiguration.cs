using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OutsourceCrm.Api.Features.Clients;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Features.Pipeline;
using OutsourceCrm.Api.Features.Staff;

namespace OutsourceCrm.Api.Features.Recruitment;

internal sealed class HeadcountRequestConfiguration : IEntityTypeConfiguration<HeadcountRequest>
{
    public void Configure(EntityTypeBuilder<HeadcountRequest> builder)
    {
        builder.Property(r => r.RoleTitle).HasMaxLength(100);
        builder.Property(r => r.Version).IsConcurrencyToken();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasOne<Client>().WithMany().HasForeignKey(r => r.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Deal>().WithMany().HasForeignKey(r => r.DealId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<RateLine>().WithMany().HasForeignKey(r => r.RateLineId).OnDelete(DeleteBehavior.Restrict);
        // A deal is won once, so it asks for staff once.
        builder.HasIndex(r => r.DealId).IsUnique();
        builder.HasOne<Deployment>().WithMany().HasForeignKey(r => r.ReplacesDeploymentId).OnDelete(DeleteBehavior.Restrict);
        // A seat is replaced once.
        builder.HasIndex(r => r.ReplacesDeploymentId).IsUnique();
    }
}
