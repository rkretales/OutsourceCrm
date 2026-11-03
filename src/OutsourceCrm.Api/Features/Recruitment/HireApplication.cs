using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Features.Staff;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

/// <summary>
/// POST /api/applications/{id}/hire: the candidate accepted the offer. Creates the staff member (or reuses the one
/// this candidate became before, now on the bench) and a Pending deployment on the request's rate, from the agreed
/// start date.
/// </summary>
internal static class HireApplication
{
    public sealed record Request(DateOnly StartDate);

    public sealed record Response(Guid StaffMemberId, Guid DeploymentId, DeploymentStatus DeploymentStatus, DateOnly StartDate);

    public static async Task<Results<Ok<Response>, NotFound>> Handle(
        Guid id, Request request, CrmDbContext db, CompanyCalendar calendar, TimeProvider clock, CancellationToken ct)
    {
        var application = await db.Applications.SingleOrDefaultAsync(a => a.Id == id, ct);
        if (application is null)
        {
            return TypedResults.NotFound();
        }

        var headcount = await db.HeadcountRequests.SingleAsync(r => r.Id == application.HeadcountRequestId, ct);
        var candidate = await db.Candidates.SingleAsync(c => c.Id == application.CandidateId, ct);
        var today = await calendar.TodayAsync(ct);

        application.Hire(clock.GetUtcNow());
        headcount.RecordHire();
        await EnsureRateHoldsAsync(db, headcount.RateLineId!.Value, request.StartDate, ct);

        var staff = await db.StaffMembers.SingleOrDefaultAsync(s => s.CandidateId == candidate.Id, ct);
        if (staff is null)
        {
            staff = StaffMember.FromCandidate(candidate, request.StartDate);
            db.StaffMembers.Add(staff);
        }
        // A placement with any client counts, including clients outside the caller's data scope.
        else if (await db.Deployments.IgnoreQueryFilters([CrmDbContext.ClientFilter]).Where(Deployment.Current).AnyAsync(d => d.StaffMemberId == staff.Id, ct))
        {
            throw new DomainException($"{staff.FullName} is already deployed. End that deployment before placing them again.");
        }

        staff.RecordDeployment();
        var deployment = Deployment.Plan(
            staff.Id, headcount.ClientId, headcount.RateLineId!.Value, request.StartDate, today, headcount.Id, application.Id);
        db.Deployments.Add(deployment);

        // The request's and staff member's versions stop two hires racing for the last position or the same person.
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(new Response(staff.Id, deployment.Id, deployment.Status, deployment.StartDate));
    }

    /// <summary>The request's rate must still bill on the start date: the line in effect, on a contract active then.</summary>
    private static async Task EnsureRateHoldsAsync(CrmDbContext db, Guid rateLineId, DateOnly startDate, CancellationToken ct)
    {
        var contract = await db.Contracts.Include(c => c.RateLines).SingleAsync(c => c.RateLines.Any(l => l.Id == rateLineId), ct);
        var line = contract.RateLines.Single(l => l.Id == rateLineId);
        if (!line.IsEffectiveOn(startDate) || contract.StatusOn(startDate) != ContractStatus.Active)
        {
            throw new FieldValidationException("startDate", ["The client's rate for this role does not cover this start date. Update the contract first."]);
        }
    }
}
