using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

/// <summary>A person the company is considering for positions, who may apply to several headcount requests.</summary>
public sealed class Candidate : ICompanyOwned
{
    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public string FullName { get; private set; } = "";

    /// <summary>Unique within the company, ignoring case.</summary>
    public string Email { get; private set; } = "";

    public string? Phone { get; private set; }

    /// <summary>A one-line summary a recruiter writes, such as "Support lead, 6 years".</summary>
    public string? Headline { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Goes up when the candidate is made an offer, so two offers at once on different requests cannot both succeed.</summary>
    public int Version { get; private set; }

    private Candidate() { }

    public static Candidate Add(string fullName, string email, string? phone, string? headline, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(),
        FullName = Text.Required(fullName, "fullName"),
        Email = Text.Required(email, "email"),
        Phone = Text.OrNull(phone),
        Headline = Text.OrNull(headline),
        CreatedAt = now,
    };

    /// <summary>Records that the candidate holds an offer; the version check makes it exclusive.</summary>
    public void RecordOffer() => Version++;
}
