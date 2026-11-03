using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Recruitment;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Contracts;

/// <summary>POST /api/contracts: a contract with its first rate lines, saved together.</summary>
internal static class CreateContract
{
    public sealed record Request(
        Guid ClientId,
        DateOnly StartDate,
        DateOnly? EndDate,
        [property: Range(0, 365)] int PaymentTermsDays,
        bool AutoRenew,
        [property: Range(1, 60)] int RenewalTermMonths = 12,
        [property: MaxLength(100)] string? Reference = null,
        IReadOnlyList<AddRateLine.Request>? RateLines = null);

    public sealed record Response(Guid Id);

    public static async Task<Created<Response>> Handle(Request request, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct)
    {
        // The Client filter applies here, so a client outside the caller's data scope reads as unknown.
        if (!await db.Clients.AnyAsync(c => c.Id == request.ClientId, ct))
        {
            throw new FieldValidationException("clientId", ["Choose a client you can see."]);
        }

        var contract = Contract.Create(request.ClientId, request.StartDate, request.EndDate, request.PaymentTermsDays, request.Reference);
        contract.SetRenewal(request.AutoRenew, request.RenewalTermMonths);
        foreach (var (line, index) in (request.RateLines ?? []).Select((line, index) => (line, index)))
        {
            try
            {
                contract.AddRateLine(line.RoleTitle, line.BillingModel, line.Rate, line.EffectiveFrom, line.EffectiveTo);
            }
            catch (FieldValidationException error)
            {
                // Point at the line in the request, as the built-in validation does for nested fields.
                throw new FieldValidationException($"rateLines[{index}].{error.Field}", error.Messages);
            }
        }

        db.Contracts.Add(contract);
        await AwaitingRequests.OpenCoveredAsync(db, contract, await calendar.TodayAsync(ct), ct);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/contracts/{contract.Id}", new Response(contract.Id));
    }
}
