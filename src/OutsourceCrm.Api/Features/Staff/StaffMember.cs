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

    /// <summary>What the person costs the company each month, for margin. Seen and set only with rates.view.</summary>
    public decimal? MonthlyCost { get; private set; }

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

    /// <summary>Adds someone hired outside recruitment (an existing employee, a transfer).</summary>
    public static StaffMember Add(string fullName, string email, string? phone, DateOnly hiredOn, decimal? monthlyCost)
    {
        var staff = new StaffMember { Id = Guid.CreateVersion7(), HiredOn = hiredOn };
        staff.ChangeDetails(fullName, email, phone);
        staff.SetMonthlyCost(monthlyCost);
        return staff;
    }

    public void ChangeDetails(string fullName, string email, string? phone)
    {
        FullName = Text.Required(fullName, "fullName");
        Email = Text.Required(email, "email");
        Phone = Text.OrNull(phone);
    }

    public void SetMonthlyCost(decimal? monthlyCost) =>
        MonthlyCost = monthlyCost is { } cost ? Money.NonNegative(cost, "monthlyCost") : null;

    /// <summary>Records a new deployment; the version check stops a second one being planned at the same time.</summary>
    public void RecordDeployment() => Version++;
}
