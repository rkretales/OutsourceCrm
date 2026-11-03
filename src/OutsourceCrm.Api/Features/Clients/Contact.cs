using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Clients;

/// <summary>A person at a client whom the company deals with. Being a contact does not give portal access.</summary>
public sealed class Contact : ICompanyOwned, IClientOwned
{
    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid ClientId { get; private set; }
    public string Name { get; private set; } = "";
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string? JobTitle { get; private set; }

    /// <summary>The first person to contact at the client. A client has at most one.</summary>
    public bool IsPrimary { get; private set; }

    private Contact() { }

    public static Contact Create(Guid clientId, string name) => new() { Id = Guid.CreateVersion7(), ClientId = clientId, Name = name.Trim() };

    public void Change(string name, string? email, string? phone, string? jobTitle)
    {
        Name = name.Trim();
        Email = Blank(email);
        Phone = Blank(phone);
        JobTitle = Blank(jobTitle);
    }

    public void MarkPrimary(bool isPrimary) => IsPrimary = isPrimary;

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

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
