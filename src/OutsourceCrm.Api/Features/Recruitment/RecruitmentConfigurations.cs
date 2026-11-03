using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OutsourceCrm.Api.Features.Clients;

namespace OutsourceCrm.Api.Features.Recruitment;

internal sealed class CandidateConfiguration : IEntityTypeConfiguration<Candidate>
{
    public void Configure(EntityTypeBuilder<Candidate> builder)
    {
        builder.Property(c => c.FullName).HasMaxLength(200);
        builder.Property(c => c.Email).HasMaxLength(254).HasColumnType("citext");
        builder.HasIndex(c => new { c.CompanyId, c.Email }).IsUnique();
        builder.Property(c => c.Phone).HasMaxLength(50);
        builder.Property(c => c.Headline).HasMaxLength(200);
        builder.Property(c => c.Version).IsConcurrencyToken();
    }
}

internal sealed class ApplicationConfiguration : IEntityTypeConfiguration<Application>
{
    public void Configure(EntityTypeBuilder<Application> builder)
    {
        builder.Property(a => a.Stage).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.Reason).HasMaxLength(500);
        builder.Ignore(a => a.IsOpen);
        builder.Property(a => a.Version).IsConcurrencyToken();
        builder.HasOne<Client>().WithMany().HasForeignKey(a => a.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HeadcountRequest>().WithMany().HasForeignKey(a => a.HeadcountRequestId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Candidate>().WithMany().HasForeignKey(a => a.CandidateId).OnDelete(DeleteBehavior.Restrict);
        // A candidate applies to a request once, so a client's decline stands.
        builder.HasIndex(a => new { a.HeadcountRequestId, a.CandidateId }).IsUnique();
        builder.HasIndex(a => new { a.CandidateId, a.Stage });
    }
}
