using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

/// <summary>
/// POST /api/headcount-requests (recruitment, for any client they can see) and POST /api/portal/headcount-requests
/// (a client asking for staff). Either way the request opens on the client's current rate for the role, or waits
/// for a contract that has one.
/// </summary>
internal static class RaiseHeadcountRequest
{
    public sealed record Request(Guid ClientId, [property: Required, MaxLength(100)] string RoleTitle, [property: Range(1, 1_000)] int Positions);

    public sealed record PortalRequest([property: Required, MaxLength(100)] string RoleTitle, [property: Range(1, 1_000)] int Positions);

    public sealed record Response(Guid Id, HeadcountRequestStatus Status);

    public static async Task<Created<Response>> Handle(
        Request request, CrmDbContext db, CompanyCalendar calendar, TimeProvider clock, CancellationToken ct)
    {
        if (!await db.Clients.AnyAsync(c => c.Id == request.ClientId, ct))
        {
            throw new FieldValidationException("clientId", ["Choose a client you can see."]);
        }

        return await RaiseAsync(db, request.ClientId, request.RoleTitle, request.Positions, calendar, clock, ct);
    }

    public static Task<Created<Response>> HandlePortal(
        PortalRequest request, CurrentUser current, CrmDbContext db, CompanyCalendar calendar, TimeProvider clock, CancellationToken ct) =>
        RaiseAsync(db, current.ClientId!.Value, request.RoleTitle, request.Positions, calendar, clock, ct);

    private static async Task<Created<Response>> RaiseAsync(
        CrmDbContext db, Guid clientId, string roleTitle, int positions, CompanyCalendar calendar, TimeProvider clock, CancellationToken ct)
    {
        var rate = await RateCard.CurrentRateAsync(db, clientId, roleTitle, await calendar.TodayAsync(ct), ct);
        var headcount = HeadcountRequest.Raise(clientId, roleTitle, positions, rate?.Id, dealId: null, clock.GetUtcNow());
        db.HeadcountRequests.Add(headcount);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/headcount-requests/{headcount.Id}", new Response(headcount.Id, headcount.Status));
    }
}
