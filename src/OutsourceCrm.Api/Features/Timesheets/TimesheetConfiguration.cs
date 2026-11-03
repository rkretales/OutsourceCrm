using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OutsourceCrm.Api.Features.Clients;
using OutsourceCrm.Api.Features.Staff;

namespace OutsourceCrm.Api.Features.Timesheets;

internal sealed class TimesheetConfiguration : IEntityTypeConfiguration<Timesheet>
{
    public void Configure(EntityTypeBuilder<Timesheet> builder)
    {
        builder.Property(t => t.Hours).HasColumnType("numeric(4,2)[]");
        builder.Property(t => t.InvoicedBy).HasColumnType("uuid[]");
        // Rebuilding or voiding an invoice finds the timesheets whose days it billed.
        builder.HasIndex(t => t.InvoicedBy).HasMethod("gin");
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(16);
        builder.Property(t => t.RejectionComment).HasMaxLength(500);
        builder.Property(t => t.Version).IsConcurrencyToken();
        builder.HasOne<Deployment>().WithMany().HasForeignKey(t => t.DeploymentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Client>().WithMany().HasForeignKey(t => t.ClientId).OnDelete(DeleteBehavior.Restrict);
        // One timesheet per deployment per week, even when two are entered at once.
        builder.HasIndex(t => new { t.DeploymentId, t.WeekStart }).IsUnique();
        // The deemed-approval job and the client's queue read submitted timesheets.
        builder.HasIndex(t => new { t.CompanyId, t.Status, t.SubmittedAt });
    }
}
