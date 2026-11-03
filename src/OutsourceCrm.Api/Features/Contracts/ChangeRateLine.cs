using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Contracts;

/// <summary>
/// PATCH /api/rate-lines/{id}: sets or clears a rate's last day. The role, billing model and rate of a line
/// never change once added, because invoices may already use them; a new rate is a new line.
/// </summary>
internal static class ChangeRateLine
{
    public sealed record Request(DateOnly? EffectiveTo);

    public static async Task<Results<NoContent, NotFound>> Handle(
        Guid id, Request request, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct)
    {
        var contract = await db.Contracts.Include(c => c.RateLines)
            .SingleOrDefaultAsync(c => c.RateLines.Any(l => l.Id == id), ct);
        if (contract is null)
        {
            return TypedResults.NotFound();
        }

        contract.EnsureRateCardOpenOn(await calendar.TodayAsync(ct));
        contract.SetRateLineLastDay(id, request.EffectiveTo);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
