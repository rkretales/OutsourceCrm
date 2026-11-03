using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Requests;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Contracts;

/// <summary>
/// PATCH /api/contracts/{id}: changes the terms and renewal. The body carries the full terms; rate lines change separately.
/// SLA overrides change only when the body includes them (an empty list removes them).
/// </summary>
internal static class ChangeContract
{
    public sealed record Request(
        DateOnly StartDate,
        DateOnly? EndDate,
        [property: Range(0, 365)] int PaymentTermsDays,
        bool AutoRenew,
        [property: Range(1, 60)] int RenewalTermMonths,
        [property: MaxLength(100)] string? Reference = null,
        IReadOnlyList<SlaOverride>? SlaOverrides = null);

    public static async Task<Results<NoContent, NotFound>> Handle(Guid id, Request request, CrmDbContext db, CancellationToken ct)
    {
        var contract = await db.Contracts.Include(c => c.RateLines).SingleOrDefaultAsync(c => c.Id == id, ct);
        if (contract is null)
        {
            return TypedResults.NotFound();
        }

        contract.ChangeTerms(request.StartDate, request.EndDate, request.PaymentTermsDays, request.Reference);
        contract.SetRenewal(request.AutoRenew, request.RenewalTermMonths);
        if (request.SlaOverrides is { } overrides)
        {
            contract.SetSlaOverrides(overrides);
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
