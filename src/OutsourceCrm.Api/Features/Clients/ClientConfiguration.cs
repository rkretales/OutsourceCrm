using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OutsourceCrm.Api.Features.Access;

namespace OutsourceCrm.Api.Features.Clients;

internal sealed class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.Property(c => c.Name).HasMaxLength(200).HasColumnType("citext");
        builder.Property(c => c.Version).IsConcurrencyToken();
        builder.HasIndex(c => new { c.CompanyId, c.Name }).IsUnique();
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(16);
        builder.Property(c => c.Industry).HasMaxLength(100);
        builder.Property(c => c.Country).HasMaxLength(2).IsFixedLength();
        builder.Property(c => c.Website).HasMaxLength(300);
        builder.Property(c => c.HealthOverrideColour).HasConversion<string>().HasMaxLength(8);
        builder.Property(c => c.HealthOverrideNote).HasMaxLength(500);
        builder.Ignore(c => c.HealthOverride);
        builder.HasOne<Company>().WithMany().HasForeignKey(c => c.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(c => c.AccountManagerId).OnDelete(DeleteBehavior.Restrict);

        builder.OwnsMany(c => c.AccountTeam, team =>
        {
            team.ToTable("account_team_members");
            team.WithOwner().HasForeignKey(m => m.ClientId);
            team.HasKey(m => new { m.ClientId, m.UserId });
            team.HasOne<AppUser>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
            // The Assigned data scope looks clients up by team member.
            team.HasIndex(m => m.UserId);
        });
        builder.Navigation(c => c.AccountTeam).HasField("_accountTeam");
    }
}
