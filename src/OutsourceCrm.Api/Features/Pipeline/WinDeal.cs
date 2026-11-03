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
/// A won renewal deal extends its contract by one renewal term.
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

        if (deal.Kind is DealKind.NewClient or DealKind.Expansion)
        {
            var client = await db.Clients.SingleAsync(c => c.Id == deal.ClientId, ct);
            ActivateClient(deal.Kind, client);
        }

        if (deal is { Kind: DealKind.Renewal, ContractId: { } contractId })
        {
            var contract = await db.Contracts.SingleAsync(c => c.Id == contractId, ct);
            contract.ExtendByOneTerm();
        }

        HeadcountRequest? request = null;
        if (deal.Kind is DealKind.NewClient or DealKind.Expansion)
        {
            request = HeadcountRequest.ForWonDeal(deal, await CurrentRateAsync(db, deal, today, ct), clock.GetUtcNow());
            db.HeadcountRequests.Add(request);
        }

        // One SaveChanges keeps the deal, the client and the request together; the deal's version stops a double win.
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(new Response(request is null
            ? null
            : new HeadcountRequestSummary(request.Id, request.Status, request.RoleTitle, request.Positions, request.RateLineId)));
    }

    /// <summary>
    /// A won prospect becomes a client, and a former client who buys again is active again. The client may have
    /// changed since the deal was opened, so the deal's kind is checked against the client as it is now.
    /// </summary>
    private static void ActivateClient(DealKind kind, Client client)
    {
        var problem = (kind, client.Status) switch
        {
            (DealKind.NewClient, ClientStatus.Former) => "This is a former client now. Lose this deal and open an expansion instead.",
            (DealKind.Expansion, ClientStatus.Prospect) => "This client is a prospect now. Lose this deal and open a new-client deal instead.",
            _ => null,
        };
        if (problem is not null)
        {
            throw new DomainException(problem);
        }

        client.ChangeStatus(ClientStatus.Active);
    }

    /// <summary>
    /// The client's rate for the deal's role today, from any active contract; role names match ignoring case. When
    /// more than one fits, the newest contract's most recent rate wins, so the choice is the same every time.
    /// </summary>
    private static async Task<RateLine?> CurrentRateAsync(CrmDbContext db, Deal deal, DateOnly today, CancellationToken ct)
    {
        var contracts = await db.Contracts.Include(c => c.RateLines).Where(c => c.ClientId == deal.ClientId).ToListAsync(ct);
        return contracts
            .Where(c => c.StatusOn(today) == ContractStatus.Active)
            .OrderByDescending(c => c.StartDate)
            .SelectMany(c => c.RateLines.OrderByDescending(l => l.EffectiveFrom))
            .FirstOrDefault(l => string.Equals(l.RoleTitle, deal.RoleTitle.Trim(), StringComparison.OrdinalIgnoreCase) && l.IsEffectiveOn(today));
    }
}
