using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Staff;

/// <summary>
/// POST /api/deployments: places a staff member from the bench on a client's rate, without a recruitment request.
/// The rate line decides the client; it must cover the start date.
/// </summary>
internal static class DeployFromBench
{
    public sealed record Request(Guid StaffMemberId, Guid RateLineId, DateOnly StartDate);

    public sealed record Response(Guid Id);

    public static async Task<Created<Response>> Handle(Request request, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct)
    {
        var staff = await db.StaffMembers.SingleOrDefaultAsync(s => s.Id == request.StaffMemberId, ct)
            ?? throw new FieldValidationException("staffMemberId", ["Choose a staff member of this company."]);
        // The Client filter applies to the rate line, so a client outside the caller's data scope reads as unknown.
        var clientId = await db.Set<RateLine>().Where(l => l.Id == request.RateLineId).Select(l => (Guid?)l.ClientId).SingleOrDefaultAsync(ct)
            ?? throw new FieldValidationException("rateLineId", ["Choose a rate on a contract you can see."]);
        await RateCard.EnsureCoversAsync(db, request.RateLineId, request.StartDate, ct);
        await Placement.EnsureFreeAsync(db, staff, ct);

        staff.RecordDeployment();
        var deployment = Deployment.Plan(staff.Id, clientId, request.RateLineId, request.StartDate, await calendar.TodayAsync(ct));
        db.Deployments.Add(deployment);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/deployments?staffMemberId={staff.Id}", new Response(deployment.Id));
    }
}
