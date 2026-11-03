using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OutsourceCrm.Api.Features.Clients;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Features.Recruitment;

namespace OutsourceCrm.Api.Features.Staff;

internal sealed class StaffMemberConfiguration : IEntityTypeConfiguration<StaffMember>
{
    public void Configure(EntityTypeBuilder<StaffMember> builder)
    {
        builder.ToTable("staff_members");
        builder.Property(s => s.FullName).HasMaxLength(200);
        builder.Property(s => s.Email).HasMaxLength(254);
        builder.Property(s => s.Phone).HasMaxLength(50);
        builder.Property(s => s.MonthlyCost).HasPrecision(18, 2);
        builder.Property(s => s.Version).IsConcurrencyToken();
        builder.HasOne<Candidate>().WithMany().HasForeignKey(s => s.CandidateId).OnDelete(DeleteBehavior.Restrict);
        // A candidate is hired once; later placements reuse the same staff member.
        builder.HasIndex(s => s.CandidateId).IsUnique();
    }
}

internal sealed class DeploymentConfiguration : IEntityTypeConfiguration<Deployment>
{
    public void Configure(EntityTypeBuilder<Deployment> builder)
    {
        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(16);
        builder.Property(d => d.EndReason).HasConversion<string>().HasMaxLength(16);
        // The calendar job looks for deployments due to start or end.
        builder.HasIndex(d => new { d.CompanyId, d.Status, d.StartDate });
        // The bench reads each person's last ended deployment.
        builder.HasIndex(d => new { d.StaffMemberId, d.Status, d.EndDate });
        builder.Property(d => d.Version).IsConcurrencyToken();
        builder.Ignore(d => d.IsCurrent);
        builder.Ignore(d => d.Period);
        builder.HasOne<StaffMember>().WithMany().HasForeignKey(d => d.StaffMemberId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Client>().WithMany().HasForeignKey(d => d.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<RateLine>().WithMany().HasForeignKey(d => d.RateLineId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HeadcountRequest>().WithMany().HasForeignKey(d => d.HeadcountRequestId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Application>().WithMany().HasForeignKey(d => d.ApplicationId).OnDelete(DeleteBehavior.Restrict);
        // At most one current (pending or active) deployment per staff member, enforced even under concurrent requests.
        builder.HasIndex(d => d.StaffMemberId).IsUnique().HasFilter("status IN ('Pending', 'Active')").HasDatabaseName("ix_deployments_one_current_per_staff_member");
    }
}
