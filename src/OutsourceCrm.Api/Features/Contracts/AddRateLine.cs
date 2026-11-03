using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Contracts;

/// <summary>POST /api/contracts/{id}/rate-lines</summary>
internal static class AddRateLine
{
    public sealed record Request(
        [property: Required, MaxLength(100)] string RoleTitle,
        BillingModel BillingModel,
        decimal Rate,
        DateOnly EffectiveFrom,
        DateOnly? EffectiveTo = null);

    public sealed record Response(Guid Id);

    public static async Task<Results<Created<Response>, NotFound>> Handle(
        Guid id, Request request, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct)
    {
        var contract = await db.Contracts.Include(c => c.RateLines).SingleOrDefaultAsync(c => c.Id == id, ct);
        if (contract is null)
        {
            return TypedResults.NotFound();
        }

        contract.EnsureRateCardOpenOn(await calendar.TodayAsync(ct));
        var line = contract.AddRateLine(request.RoleTitle, request.BillingModel, request.Rate, request.EffectiveFrom, request.EffectiveTo);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/contracts/{id}", new Response(line.Id));
    }
}
