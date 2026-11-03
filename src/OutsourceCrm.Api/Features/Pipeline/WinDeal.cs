using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Clients;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Features.Recruitment;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Pipeline;

/// <summary>
/// POST /api/deals/{id}/win. A won new-client deal makes its prospect a client; a won new-client or expansion
/// deal asks recruitment for its seats, on the client's current rate for the role when the rate card has one.
/// </summary>
internal static class WinDeal
{
    public sealed record HeadcountRequestSummary(Guid Id, HeadcountRequestStatus Status, string RoleTitle, int Positions, Guid? RateLineId);

    public sealed record Response(HeadcountRequestSummary? HeadcountRequest);

    public static async Task<Results<Ok<Response>, NotFound>> Handle(
        Guid id, CrmDbContext db, CompanyCalendar calendar, TimeProvider clock, CancellationToken ct)
    {
        var deal = await db.Deals.SingleOrDefaultAsync(d => d.Id == id, ct);
        if (deal is null)
        {
            return TypedResults.NotFound();
        }

        var today = await calendar.TodayAsync(ct);
        deal.Win(today);

        if (deal.Kind == DealKind.NewClient)
        {
            var client = await db.Clients.SingleAsync(c => c.Id == deal.ClientId, ct);
            client.ChangeStatus(ClientStatus.Active);
        }

        HeadcountRequest? request = null;
        if (deal.Kind is DealKind.NewClient or DealKind.Expansion)
        {
            request = HeadcountRequest.ForWonDeal(deal, await CurrentRateAsync(db, deal, today, ct), clock.GetUtcNow());
            db.Add(request);
        }

        // One SaveChanges keeps the deal, the client and the request together; the deal's version stops a double win.
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(new Response(request is null
            ? null
            : new HeadcountRequestSummary(request.Id, request.Status, request.RoleTitle, request.Positions, request.RateLineId)));
    }

    /// <summary>The client's rate for the deal's role today, from any active contract. Role names match ignoring case.</summary>
    private static async Task<RateLine?> CurrentRateAsync(CrmDbContext db, Deal deal, DateOnly today, CancellationToken ct)
    {
        var contracts = await db.Contracts.Include(c => c.RateLines).Where(c => c.ClientId == deal.ClientId).ToListAsync(ct);
        return contracts
            .Where(c => c.StatusOn(today) == ContractStatus.Active)
            .SelectMany(c => c.RateLines)
            .FirstOrDefault(l => string.Equals(l.RoleTitle, deal.RoleTitle.Trim(), StringComparison.OrdinalIgnoreCase)
                && l.EffectiveFrom <= today && (l.EffectiveTo ?? DateOnly.MaxValue) >= today);
    }
}
