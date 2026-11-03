using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Clients;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Pipeline;

/// <summary>
/// POST /api/deals: a new-client deal for a prospect, or an expansion for an existing client (a former client
/// coming back included). Renewal deals open themselves.
/// </summary>
internal static class OpenDeal
{
    public sealed record Request(
        Guid ClientId,
        DealKind Kind,
        [property: Required, MaxLength(200)] string Title,
        Guid OwnerId,
        [property: Range(1, 10_000)] int Seats,
        [property: Required, MaxLength(100)] string RoleTitle,
        decimal MonthlyRate,
        DateOnly ExpectedCloseDate);

    public sealed record Response(Guid Id);

    public static async Task<Created<Response>> Handle(Request request, CrmDbContext db, CancellationToken ct)
    {
        // The Client filter applies, so a client outside the caller's data scope reads as unknown.
        var status = await db.Clients.Where(c => c.Id == request.ClientId).Select(c => (ClientStatus?)c.Status).SingleOrDefaultAsync(ct)
            ?? throw new FieldValidationException("clientId", ["Choose a client you can see."]);
        EnsureKindFits(request.Kind, status);
        await ClientRules.EnsureInternalUsersAsync(db, [request.OwnerId], "ownerId", ct);

        var deal = Deal.Open(
            request.ClientId, request.Kind, request.Title, request.OwnerId, request.Seats, request.RoleTitle, request.MonthlyRate,
            request.ExpectedCloseDate);
        db.Deals.Add(deal);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/deals/{deal.Id}", new Response(deal.Id));
    }

    private static void EnsureKindFits(DealKind kind, ClientStatus status)
    {
        var problem = (kind, status) switch
        {
            (DealKind.Renewal, _) => $"Renewal deals are opened automatically, {RenewalDeals.DaysAhead} days before a contract ends.",
            (DealKind.NewClient, not ClientStatus.Prospect) => "A new-client deal is for a prospect. For an existing client, open an expansion.",
            (DealKind.Expansion, ClientStatus.Prospect) => "An expansion is for an existing client. For a prospect, open a new-client deal.",
            _ => null,
        };
        if (problem is not null)
        {
            throw new FieldValidationException("kind", [problem]);
        }
    }
}
