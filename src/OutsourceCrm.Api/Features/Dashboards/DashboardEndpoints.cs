using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Features.Clients;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Features.Invoicing;
using OutsourceCrm.Api.Features.Pipeline;
using OutsourceCrm.Api.Features.Requests;
using OutsourceCrm.Api.Features.Staff;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Dashboards;

/// <summary>
/// Read-only summaries for the four dashboards. Every figure is worked out from the records the caller can see, so an
/// account manager's dashboards cover their own clients.
/// </summary>
internal static class DashboardEndpoints
{
    public static void MapDashboards(this RouteGroupBuilder api)
    {
        var dashboards = api.MapGroup("/dashboards").WithTags("Dashboards");
        dashboards.MapGet("/workforce", Workforce).RequirePermission(Permissions.ReportsOperational);
        dashboards.MapGet("/accounts", Accounts).RequirePermission(Permissions.ReportsOperational);
        dashboards.MapGet("/financial", Financial).RequirePermission(Permissions.ReportsFinancial);
        dashboards.MapGet("/sales", Sales).RequirePermission(Permissions.PipelineView);
    }

    public sealed record MonthCount(string Month, int Count);

    public sealed record MonthAmount(string Month, decimal Amount);

    public sealed record WorkforceDashboard(
        int Placed, int StartingSoon, int OnBench, double AverageDaysOnBench, double UtilisationPercent, double Attrition90DaysPercent,
        IReadOnlyList<MonthCount> HeadcountByMonth);

    public sealed record ClientHealthRow(Guid ClientId, string Name, HealthColour Colour, IReadOnlyList<string> Reasons);

    public sealed record AccountsDashboard(
        IReadOnlyList<ClientHealthRow> Clients, int RenewalsDue90Days, int OpenRequests, int RequestsAtRiskOrBreached, int Breaches30Days);

    /// <summary><see cref="StaffCost"/>, <see cref="Margin"/> and <see cref="MarginPercent"/> are left out without rates.view.</summary>
    public sealed record MonthFinancials(
        string Month, decimal Billable,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? StaffCost,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? Margin,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? MarginPercent);

    public sealed record FinancialDashboard(IReadOnlyList<MonthAmount> RevenueByMonth, decimal Outstanding, decimal Overdue, MonthFinancials LastMonth);

    public sealed record SalesDashboard(
        decimal WeightedForecast, int OpenDeals, decimal OpenMonthlyValue, int Won90Days, decimal WonMonthlyValue90Days, int Lost90Days,
        decimal WinRatePercent, IReadOnlyList<DealEndpoints.StageForecast> Stages);

    private static async Task<WorkforceDashboard> Workforce(CrmDbContext db, CompanyCalendar calendar, CancellationToken ct)
    {
        var today = await calendar.TodayAsync(ct);
        var deployments = await db.Deployments.Where(d => d.Status != DeploymentStatus.Cancelled)
            .Select(d => new { d.StaffMemberId, d.Status, d.StartDate, d.EndDate, d.EndReason })
            .ToListAsync(ct);
        var placed = deployments.Count(d => d.Status == DeploymentStatus.Active);
        var starting = deployments.Count(d => d.Status == DeploymentStatus.Pending);

        // The bench is company-wide: someone placed with any client is not on it. Utilisation compares it with everyone
        // placed company-wide, so an account manager's figure is not their own clients against the whole bench.
        var allDeployments = db.Deployments.IgnoreQueryFilters([CrmDbContext.ClientFilter]);
        var current = await allDeployments.Where(Deployment.Current).Select(d => d.StaffMemberId).ToListAsync(ct);
        var placedCompanyWide = await allDeployments.CountAsync(d => d.Status == DeploymentStatus.Active, ct);
        var bench = await db.StaffMembers.Where(s => !current.Contains(s.Id))
            .Select(s => new
            {
                s.HiredOn,
                LastEnded = allDeployments.Where(d => d.StaffMemberId == s.Id && d.Status == DeploymentStatus.Ended).Max(d => d.EndDate),
            })
            .ToListAsync(ct);
        var averageBench = bench.Count == 0 ? 0 : Math.Round(bench.Average(b => Bench.DaysOn(today, b.HiredOn, b.LastEnded)), 1);

        var exits = deployments.Count(d => d.Status == DeploymentStatus.Ended && d.EndDate >= today.AddDays(-90)
            && d.EndReason is EndReason.Resigned or EndReason.Terminated);
        var months = LastMonths(today, 12);
        // Each month's headcount at its last day; the current month's as of today, not a month end still to come.
        var headcount = months.Select(m =>
        {
            var asOf = m.Last < today ? m.Last : today;
            return new MonthCount(m.ToString(), deployments.Count(d => d.StartDate <= asOf && (d.EndDate is null || d.EndDate >= asOf)
                && d.Status != DeploymentStatus.Pending));
        }).ToList();
        var averageHeadcount = headcount.TakeLast(3).Average(h => h.Count);

        return new WorkforceDashboard(
            placed, starting, bench.Count, averageBench,
            Percent(placedCompanyWide, placedCompanyWide + bench.Count),
            averageHeadcount == 0 ? 0 : Math.Round(exits / averageHeadcount * 100, 1),
            headcount);
    }

    private static async Task<AccountsDashboard> Accounts(CrmDbContext db, CompanyCalendar calendar, TimeProvider clock, CancellationToken ct)
    {
        var today = await calendar.TodayAsync(ct);
        var now = clock.GetUtcNow();
        var clients = await db.Clients.Where(c => c.Status == ClientStatus.Active).OrderBy(c => c.Name).Select(c => new { c.Id, c.Name }).ToListAsync(ct);
        var health = await HealthSignalsReader.AssessAsync(db, [.. clients.Select(c => c.Id)], today, now, ct);
        var renewals = await db.Contracts.CountAsync(c => c.EndDate >= today && c.EndDate <= today.AddDays(90), ct);

        var open = await db.Requests.Include(r => r.History).Where(ClientRequest.IsOpen).ToListAsync(ct);
        var policy = await SlaPolicy.LoadAsync(db, open, ct);
        var urgent = open.Count(r =>
        {
            var (first, resolution) = policy.Read(r, now);
            return first.State is SlaState.AtRisk or SlaState.Breached || resolution.State is SlaState.AtRisk or SlaState.Breached;
        });
        var since30 = now.AddDays(-30);
        // Each target missed is a breach, as in client health.
        var breaches = await db.Requests.CountAsync(r => r.FirstResponseBreachedAt >= since30, ct)
            + await db.Requests.CountAsync(r => r.ResolutionBreachedAt >= since30, ct);

        return new AccountsDashboard(
            // Worst first, so the accounts needing attention lead.
            [.. clients.Select(c => new ClientHealthRow(c.Id, c.Name, health[c.Id].Colour, health[c.Id].Reasons))
                .OrderByDescending(r => r.Colour).ThenBy(r => r.Name, StringComparer.Ordinal)],
            renewals, open.Count, urgent, breaches);
    }

    private static async Task<FinancialDashboard> Financial(CrmDbContext db, CompanyCalendar calendar, UserAccess access, CancellationToken ct)
    {
        var today = await calendar.TodayAsync(ct);
        var months = LastMonths(today, 12);
        var first = months[0].First;
        var invoiced = await db.Invoices
            .Where(i => (i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.Paid) && i.Month >= first)
            .GroupBy(i => i.Month).Select(g => new { Month = g.Key, Amount = g.Sum(i => i.Subtotal) })
            .ToDictionaryAsync(g => g.Month, g => g.Amount, ct);
        var unpaid = await db.Invoices.Where(i => i.Status == InvoiceStatus.Issued).Select(i => new { i.Total, i.DueOn }).ToListAsync(ct);

        var lastMonth = BillingMonth.Of(today.AddMonths(-1));
        var seesCost = (await access.GetAsync(ct)).Has(Permissions.RatesView);
        return new FinancialDashboard(
            [.. months.Select(m => new MonthAmount(m.ToString(), invoiced.GetValueOrDefault(m.First)))],
            unpaid.Sum(i => i.Total),
            unpaid.Where(i => i.DueOn < today).Sum(i => i.Total),
            await MonthFinancialsAsync(db, lastMonth, seesCost, ct));
    }

    /// <summary>
    /// What a month's per-seat work was worth and cost: each deployment's share of its role's rates (split at rate
    /// changes, as the invoice run does) and of its person's monthly cost, by calendar day. Hourly work is billed from
    /// timesheets and is not in this figure.
    /// </summary>
    private static async Task<MonthFinancials> MonthFinancialsAsync(CrmDbContext db, BillingMonth month, bool seesCost, CancellationToken ct)
    {
        var rows = await db.Deployments
            .Where(d => d.Status != DeploymentStatus.Cancelled && d.StartDate <= month.Last && (d.EndDate == null || d.EndDate >= month.First))
            .Join(db.StaffMembers, d => d.StaffMemberId, s => s.Id, (d, s) => new { d.RateLineId, d.StartDate, d.EndDate, s.MonthlyCost })
            .ToListAsync(ct);
        var lineIds = rows.Select(r => r.RateLineId).Distinct().ToList();
        var contracts = await db.Contracts.AsNoTracking().Include(c => c.RateLines)
            .Where(c => c.RateLines.Any(l => lineIds.Contains(l.Id)))
            .ToListAsync(ct);
        var lines = contracts.SelectMany(c => c.RateLines.Select(l => (Contract: c, Line: l))).ToDictionary(x => x.Line.Id);
        var perSeat = rows.Where(r => lines[r.RateLineId].Line.BillingModel == BillingModel.PerSeatMonthly).ToList();

        var billable = perSeat.Sum(r =>
        {
            var (contract, line) = lines[r.RateLineId];
            return Proration.PerSeat(month, r.StartDate, r.EndDate, SeatRates.For(contract, line.RoleTitle)).Sum(c => c.Amount);
        });
        if (!seesCost)
        {
            return new MonthFinancials(month.ToString(), billable, null, null, null);
        }

        var cost = perSeat.Where(r => r.MonthlyCost is not null)
            .Sum(r => Proration.PerSeat(month, r.StartDate, r.EndDate, [new RatePeriod(month.First, null, r.MonthlyCost!.Value)]).Sum(c => c.Amount));
        var margin = billable - cost;
        return new MonthFinancials(month.ToString(), billable, cost, margin, billable == 0 ? 0 : Math.Round(margin / billable * 100, 1));
    }

    private static async Task<SalesDashboard> Sales(CrmDbContext db, CompanyCalendar calendar, CancellationToken ct)
    {
        var today = await calendar.TodayAsync(ct);
        var deals = await db.Deals.Select(d => new { d.Stage, d.Seats, d.MonthlyRate, d.ClosedOn }).ToListAsync(ct);
        var open = deals.Where(d => d.Stage is not (DealStage.Won or DealStage.Lost)).ToList();
        var since = today.AddDays(-90);
        var won = deals.Where(d => d.Stage == DealStage.Won && d.ClosedOn >= since).ToList();
        var lost = deals.Count(d => d.Stage == DealStage.Lost && d.ClosedOn >= since);
        var stages = Deal.OpenStages.Select(stage =>
        {
            var inStage = open.Where(d => d.Stage == stage).ToList();
            var value = inStage.Sum(d => d.Seats * d.MonthlyRate);
            return new DealEndpoints.StageForecast(stage, (int)(Deal.Probability(stage) * 100), inStage.Count, value, Proration.Round(value * Deal.Probability(stage)));
        }).ToList();

        return new SalesDashboard(
            stages.Sum(s => s.WeightedValue), open.Count, open.Sum(d => d.Seats * d.MonthlyRate), won.Count, won.Sum(d => d.Seats * d.MonthlyRate), lost,
            won.Count + lost == 0 ? 0 : Math.Round(won.Count * 100m / (won.Count + lost), 1), stages);
    }

    /// <summary>The <paramref name="count"/> calendar months ending with the current one, oldest first.</summary>
    private static List<BillingMonth> LastMonths(DateOnly today, int count) =>
        [.. Enumerable.Range(0, count).Select(i => BillingMonth.Of(today.AddMonths(i - count + 1)))];

    private static double Percent(int part, int whole) => whole == 0 ? 0 : Math.Round(part * 100.0 / whole, 1);
}
