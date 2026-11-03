using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace OutsourceCrm.Api.Features.Clients;

internal sealed class ContactConfiguration : IEntityTypeConfiguration<Contact>
{
    public void Configure(EntityTypeBuilder<Contact> builder)
    {
        builder.Property(c => c.Name).HasMaxLength(200);
        builder.Property(c => c.Email).HasMaxLength(256);
        builder.Property(c => c.Phone).HasMaxLength(50);
        builder.Property(c => c.JobTitle).HasMaxLength(100);
        builder.HasOne<Client>().WithMany().HasForeignKey(c => c.ClientId).OnDelete(DeleteBehavior.Cascade);
        // At most one primary contact per client, enforced by the database as well as by the endpoint.
        builder.HasIndex(c => c.ClientId).IsUnique().HasFilter("is_primary").HasDatabaseName("ix_contacts_one_primary_per_client");
        builder.HasIndex(c => c.ClientId);
    }
}
