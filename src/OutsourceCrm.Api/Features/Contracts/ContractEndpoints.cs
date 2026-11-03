using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Features.Requests;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Contracts;

/// <summary>Routes for contracts and their rate cards. Slices with rules live in their own files.</summary>
internal static class ContractEndpoints
{
    public static void MapContracts(this RouteGroupBuilder api)
    {
        var contracts = api.MapGroup("/contracts").WithTags("Contracts");
        contracts.MapGet("/", ListContracts).RequirePermission(Permissions.ContractsView);
        contracts.MapGet("/renewals-due", ListRenewalsDue).RequirePermission(Permissions.ContractsView);
        contracts.MapGet("/current-rates", ListCurrentRates).RequirePermission(Permissions.ContractsView);
        contracts.MapGet("/{id:guid}", GetContract).RequirePermission(Permissions.ContractsView);
        contracts.MapPost("/", CreateContract.Handle).RequirePermission(Permissions.ContractsManage);
        contracts.MapPatch("/{id:guid}", ChangeContract.Handle).RequirePermission(Permissions.ContractsManage);
        contracts.MapPost("/{id:guid}/rate-lines", AddRateLine.Handle).RequirePermission(Permissions.ContractsManage);
        api.MapPatch("/rate-lines/{id:guid}", ChangeRateLine.Handle).WithTags("Contracts").RequirePermission(Permissions.ContractsManage);
    }

    public sealed record ContractListItem(
        Guid Id, Guid ClientId, string ClientName, string? Reference, DateOnly StartDate, DateOnly? EndDate,
        ContractStatus Status, bool AutoRenew);

    public sealed record RateLineResponse(
        Guid Id, string RoleTitle, BillingModel BillingModel, decimal Rate, DateOnly EffectiveFrom, DateOnly? EffectiveTo);

    public sealed record ContractDetail(
        Guid Id, Guid ClientId, string ClientName, string? Reference, DateOnly StartDate, DateOnly? EndDate, ContractStatus Status,
        int PaymentTermsDays, bool AutoRenew, int RenewalTermMonths, IReadOnlyList<RateLineResponse> RateLines, IReadOnlyList<SlaOverride> SlaOverrides);

    private static async Task<Paged<ContractListItem>> ListContracts(
        [AsParameters] PageRequest page, Guid? clientId, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct)
    {
        var contracts = db.Contracts.AsQueryable();
        if (clientId is { } wanted)
        {
            contracts = contracts.Where(c => c.ClientId == wanted);
        }

        var today = await calendar.TodayAsync(ct);
        var rows = await contracts
            .OrderByDescending(c => c.StartDate).ThenBy(c => c.Id)
            .Join(db.Clients, c => c.ClientId, cl => cl.Id, (c, cl) => new { Contract = c, ClientName = cl.Name })
            .ToPagedAsync(page, ct);

        return new Paged<ContractListItem>(
            [.. rows.Items.Select(r => new ContractListItem(
                r.Contract.Id, r.Contract.ClientId, r.ClientName, r.Contract.Reference, r.Contract.StartDate, r.Contract.EndDate,
                r.Contract.StatusOn(today), r.Contract.AutoRenew))],
            rows.Page, rows.PageSize, rows.Total);
    }

    public sealed record RenewalDue(
        Guid Id, Guid ClientId, string ClientName, string? Reference, DateOnly EndDate, int DaysLeft, bool AutoRenew);

    /// <summary>
    /// Contracts that end within the window (30, 60 or 90 days), soonest first. Unpaged: the window keeps it short,
    /// and the list is a to-do list that should be seen whole.
    /// </summary>
    private static async Task<IReadOnlyList<RenewalDue>> ListRenewalsDue(
        [AllowedValues(30, 60, 90)] int? window, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct)
    {
        var today = await calendar.TodayAsync(ct);
        var last = today.AddDays(window ?? 90);
        var rows = await db.Contracts
            .Where(c => c.EndDate >= today && c.EndDate <= last)
            .OrderBy(c => c.EndDate).ThenBy(c => c.Id)
            .Join(db.Clients, c => c.ClientId, cl => cl.Id, (c, cl) => new { c.Id, c.ClientId, ClientName = cl.Name, c.Reference, c.EndDate, c.AutoRenew })
            .ToListAsync(ct);
        return [.. rows.Select(r => new RenewalDue(
            r.Id, r.ClientId, r.ClientName, r.Reference, r.EndDate!.Value, r.EndDate.Value.DayNumber - today.DayNumber, r.AutoRenew))];
    }

    public sealed record CurrentRate(Guid RateLineId, string RoleTitle, BillingModel BillingModel, string? ContractReference);

    /// <summary>The roles a client can be staffed in today: each rate line in effect on an active contract. For placing people.</summary>
    private static async Task<IReadOnlyList<CurrentRate>> ListCurrentRates(Guid clientId, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct)
    {
        var today = await calendar.TodayAsync(ct);
        var contracts = await db.Contracts.AsNoTracking().Include(c => c.RateLines).Where(c => c.ClientId == clientId).ToListAsync(ct);
        return [.. contracts
            .Where(c => c.StatusOn(today) == ContractStatus.Active)
            .SelectMany(c => c.RateLines.Where(l => l.IsEffectiveOn(today)).Select(l => new CurrentRate(l.Id, l.RoleTitle, l.BillingModel, c.Reference)))
            .OrderBy(r => r.RoleTitle, StringComparer.OrdinalIgnoreCase)];
    }

    private static async Task<Results<Ok<ContractDetail>, NotFound>> GetContract(
        Guid id, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct)
    {
        var row = await db.Contracts.AsNoTracking()
            .Include(c => c.RateLines)
            .Where(c => c.Id == id)
            .Join(db.Clients, c => c.ClientId, cl => cl.Id, (c, cl) => new { Contract = c, ClientName = cl.Name })
            .SingleOrDefaultAsync(ct);
        if (row is null)
        {
            return TypedResults.NotFound();
        }

        var contract = row.Contract;
        return TypedResults.Ok(new ContractDetail(
            contract.Id, contract.ClientId, row.ClientName, contract.Reference, contract.StartDate, contract.EndDate,
            contract.StatusOn(await calendar.TodayAsync(ct)), contract.PaymentTermsDays, contract.AutoRenew, contract.RenewalTermMonths,
            [.. contract.RateLines
                .OrderBy(l => l.RoleTitle, StringComparer.OrdinalIgnoreCase).ThenBy(l => l.EffectiveFrom)
                .Select(l => new RateLineResponse(l.Id, l.RoleTitle, l.BillingModel, l.Rate, l.EffectiveFrom, l.EffectiveTo))],
            contract.SlaOverrides));
    }
}
