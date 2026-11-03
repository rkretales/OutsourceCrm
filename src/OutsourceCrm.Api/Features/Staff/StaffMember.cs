using OutsourceCrm.Api.Features.Recruitment;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Staff;

/// <summary>A person the company employs to work for clients. Staff members do not sign in.</summary>
public sealed class StaffMember : ICompanyOwned
{
    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public string FullName { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string? Phone { get; private set; }
    public DateOnly HiredOn { get; private set; }

    /// <summary>The candidate this person was hired as, so recruitment redeploys them instead of hiring them twice.</summary>
    public Guid? CandidateId { get; private set; }

    /// <summary>Goes up when the staff member is deployed, so two deployments at once cannot both succeed.</summary>
    public int Version { get; private set; }

    private StaffMember() { }

    public static StaffMember FromCandidate(Candidate candidate, DateOnly hiredOn) => new()
    {
        Id = Guid.CreateVersion7(),
        CandidateId = candidate.Id,
        FullName = Text.Required(candidate.FullName, "fullName"),
        Email = Text.Required(candidate.Email, "email"),
        Phone = Text.OrNull(candidate.Phone),
        HiredOn = hiredOn,
    };

    /// <summary>Records a new deployment; the version check stops a second one being planned at the same time.</summary>
    public void RecordDeployment() => Version++;
}
