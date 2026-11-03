using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;
using static OutsourceCrm.Api.Features.Clients.ClientEndpoints;

namespace OutsourceCrm.Api.Features.Pipeline;

/// <summary>Routes for the sales pipeline. Slices with rules live in their own files.</summary>
internal static class DealEndpoints
{
    public static void MapPipeline(this RouteGroupBuilder api)
    {
        var deals = api.MapGroup("/deals").WithTags("Pipeline");
        deals.MapGet("/", ListDeals).RequirePermission(Permissions.PipelineView);
        deals.MapGet("/forecast", GetForecast).RequirePermission(Permissions.PipelineView);
        deals.MapGet("/{id:guid}", GetDeal).RequirePermission(Permissions.PipelineView);
        deals.MapPost("/", OpenDeal.Handle).RequirePermission(Permissions.PipelineManage);
        deals.MapPatch("/{id:guid}", ChangeDeal.Handle).RequirePermission(Permissions.PipelineManage);
        deals.MapPost("/{id:guid}/stage", MoveDealStage.Handle).RequirePermission(Permissions.PipelineManage);
        deals.MapPost("/{id:guid}/win", WinDeal.Handle).RequirePermission(Permissions.PipelineManage);
        deals.MapPost("/{id:guid}/lose", LoseDeal.Handle).RequirePermission(Permissions.PipelineManage);
    }

    public sealed record DealResponse(
        Guid Id, string Title, DealKind Kind, DealStage Stage, Guid ClientId, string ClientName, PersonSummary Owner,
        int Seats, string RoleTitle, decimal MonthlyRate, decimal MonthlyValue, decimal WeightedValue,
        DateOnly ExpectedCloseDate, DateOnly? ClosedOn, string? LostReason, Guid? ContractId);

    public sealed record StageForecast(DealStage Stage, int Count, decimal MonthlyValue, decimal WeightedValue);

    public sealed record Forecast(IReadOnlyList<StageForecast> Stages, decimal MonthlyTotal, decimal WeightedTotal);

    public static readonly DealStage[] OpenStages = [DealStage.Lead, DealStage.Qualified, DealStage.Proposal, DealStage.Negotiation];

    /// <summary>Deals the caller can see, soonest expected close first. <paramref name="open"/> keeps only open (or only closed) deals.</summary>
    private static async Task<Paged<DealResponse>> ListDeals(
        [AsParameters] PageRequest page, DealStage? stage, Guid? clientId, bool? open, CrmDbContext db, CancellationToken ct)
    {
        var deals = db.Deals.AsQueryable();
        if (stage is { } wantedStage)
        {
            deals = deals.Where(d => d.Stage == wantedStage);
        }

        if (clientId is { } wantedClient)
        {
            deals = deals.Where(d => d.ClientId == wantedClient);
        }

        if (open is { } wantOpen)
        {
            deals = deals.Where(d => (d.Stage != DealStage.Won && d.Stage != DealStage.Lost) == wantOpen);
        }

        var rows = await WithNames(deals.OrderBy(d => d.ExpectedCloseDate).ThenBy(d => d.Id), db).ToPagedAsync(page, ct);
        return new Paged<DealResponse>([.. rows.Items.Select(ToResponse)], rows.Page, rows.PageSize, rows.Total);
    }

    private static async Task<Results<Ok<DealResponse>, NotFound>> GetDeal(Guid id, CrmDbContext db, CancellationToken ct)
    {
        var row = await WithNames(db.Deals.Where(d => d.Id == id), db).SingleOrDefaultAsync(ct);
        return row is null ? TypedResults.NotFound() : TypedResults.Ok(ToResponse(row));
    }

    /// <summary>Open deals by stage, each stage weighted by its probability. Every open stage is listed, even when empty.</summary>
    private static async Task<Forecast> GetForecast(CrmDbContext db, CancellationToken ct)
    {
        var totals = await db.Deals
            .Where(d => d.Stage != DealStage.Won && d.Stage != DealStage.Lost)
            .GroupBy(d => d.Stage)
            .Select(g => new { Stage = g.Key, Count = g.Count(), Value = g.Sum(d => d.Seats * d.MonthlyRate) })
            .ToDictionaryAsync(t => t.Stage, ct);

        var stages = OpenStages.Select(stage => totals.TryGetValue(stage, out var t)
                ? new StageForecast(stage, t.Count, t.Value, t.Value * Deal.Probability(stage))
                : new StageForecast(stage, 0, 0m, 0m))
            .ToList();
        return new Forecast(stages, stages.Sum(s => s.MonthlyValue), stages.Sum(s => s.WeightedValue));
    }

    private sealed record DealRow(Deal Deal, string ClientName, PersonSummary Owner);

    private static IQueryable<DealRow> WithNames(IQueryable<Deal> deals, CrmDbContext db) =>
        deals
            .Join(db.Clients, d => d.ClientId, c => c.Id, (d, c) => new { Deal = d, ClientName = c.Name })
            .Join(db.CompanyUsers, x => x.Deal.OwnerId, u => u.Id, (x, u) =>
                new DealRow(x.Deal, x.ClientName, new PersonSummary(u.Id, u.DisplayName, u.Email!)));

    private static DealResponse ToResponse(DealRow row)
    {
        var d = row.Deal;
        return new DealResponse(
            d.Id, d.Title, d.Kind, d.Stage, d.ClientId, row.ClientName, row.Owner, d.Seats, d.RoleTitle, d.MonthlyRate,
            d.MonthlyValue, d.WeightedValue, d.ExpectedCloseDate, d.ClosedOn, d.LostReason, d.ContractId);
    }
}
