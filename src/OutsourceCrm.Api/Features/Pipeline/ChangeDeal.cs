using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Clients;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Pipeline;

/// <summary>PATCH /api/deals/{id}: fields left out of the body are left as they are. Only open deals change.</summary>
internal static class ChangeDeal
{
    public sealed record Request(
        [property: MaxLength(200)] string? Title = null,
        Guid? OwnerId = null,
        [property: Range(1, 10_000)] int? Seats = null,
        [property: MaxLength(100)] string? RoleTitle = null,
        decimal? MonthlyRate = null,
        DateOnly? ExpectedCloseDate = null);

    public static async Task<Results<NoContent, NotFound>> Handle(Guid id, Request request, CrmDbContext db, CancellationToken ct)
    {
        var deal = await db.Deals.SingleOrDefaultAsync(d => d.Id == id, ct);
        if (deal is null)
        {
            return TypedResults.NotFound();
        }

        if (request.OwnerId is { } ownerId)
        {
            await ClientRules.EnsureInternalUsersAsync(db, [ownerId], "ownerId", ct);
        }

        deal.Describe(
            request.Title ?? deal.Title, request.OwnerId ?? deal.OwnerId, request.Seats ?? deal.Seats, request.RoleTitle ?? deal.RoleTitle,
            request.MonthlyRate ?? deal.MonthlyRate, request.ExpectedCloseDate ?? deal.ExpectedCloseDate);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
