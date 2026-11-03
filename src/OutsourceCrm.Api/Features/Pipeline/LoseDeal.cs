using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Pipeline;

/// <summary>POST /api/deals/{id}/lose: closes a deal as lost, with the reason, for later review of why deals are lost.</summary>
internal static class LoseDeal
{
    public sealed record Request([property: MaxLength(500)] string Reason);

    public static async Task<Results<NoContent, NotFound>> Handle(
        Guid id, Request request, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct)
    {
        var deal = await db.Deals.SingleOrDefaultAsync(d => d.Id == id, ct);
        if (deal is null)
        {
            return TypedResults.NotFound();
        }

        deal.Lose(request.Reason, await calendar.TodayAsync(ct));
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
