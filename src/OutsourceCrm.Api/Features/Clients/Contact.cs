using OutsourceCrm.Api.Infrastructure;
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

    public static Contact Create(Guid clientId, string name, string? email, string? phone, string? jobTitle)
    {
        var contact = new Contact { Id = Guid.CreateVersion7(), ClientId = clientId };
        contact.Change(name, email, phone, jobTitle);
        return contact;
    }

    public void Change(string name, string? email, string? phone, string? jobTitle)
    {
        Name = Text.Required(name, "name");
        Email = Text.OrNull(email);
        Phone = Text.OrNull(phone);
        JobTitle = Text.OrNull(jobTitle);
    }

    public void MarkPrimary(bool isPrimary) => IsPrimary = isPrimary;
}
