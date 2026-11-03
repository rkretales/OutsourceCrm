using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Features.Clients;

namespace OutsourceCrm.Api.Features.Requests;

internal sealed class ClientRequestConfiguration : IEntityTypeConfiguration<ClientRequest>
{
    public void Configure(EntityTypeBuilder<ClientRequest> builder)
    {
        builder.ToTable("requests");
        builder.Property(r => r.Title).HasMaxLength(200);
        builder.Property(r => r.Category).HasConversion<string>().HasMaxLength(16);
        builder.Property(r => r.Priority).HasConversion<string>().HasMaxLength(4);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(16);
        builder.Property(r => r.Version).IsConcurrencyToken();
        builder.HasOne<Client>().WithMany().HasForeignKey(r => r.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(r => r.AssigneeId).OnDelete(DeleteBehavior.SetNull);
        // The watch job and the open-requests lists read requests by status.
        builder.HasIndex(r => new { r.CompanyId, r.Status });

        builder.OwnsMany(r => r.Messages, message =>
        {
            message.ToTable("request_messages");
            message.WithOwner().HasForeignKey("RequestId");
            message.HasKey(m => m.Id);
            message.Property(m => m.Id).ValueGeneratedNever();
            message.Property(m => m.Body).HasMaxLength(4000);
        });
        builder.Navigation(r => r.Messages).HasField("_messages");

        builder.OwnsMany(r => r.History, change =>
        {
            change.ToTable("request_status_changes");
            change.WithOwner().HasForeignKey("RequestId");
            change.Property<int>("Id").ValueGeneratedOnAdd();
            change.HasKey("Id");
            change.Property(c => c.Status).HasConversion<string>().HasMaxLength(16);
        });
        builder.Navigation(r => r.History).HasField("_history");
    }
}
