using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Features.Staff;
using OutsourceCrm.Api.Features.Timesheets;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Invoicing;

/// <summary>
/// Creates or rebuilds one draft per contract that has something to bill for the month. Issued, paid and voided
/// invoices are never touched. Manual lines survive a rebuild. A draft that would total nothing is removed (or not created).
/// </summary>
public static class InvoiceRun
{
    public sealed record Result(string Month, IReadOnlyList<Guid> Drafts, int Removed);

    public static async Task<Result> RunAsync(CrmDbContext db, BillingMonth month, CancellationToken ct)
    {
        var taxRate = await db.Companies.Where(c => c.Id == db.CompanyScope.CompanyId).Select(c => c.TaxRatePercent).SingleAsync(ct);
        var contracts = await db.Contracts.Include(c => c.RateLines)
            // Contracts that ended in the past year too: hours approved late are billed on the next run after the contract ends.
            .Where(c => c.StartDate <= month.Last && (c.EndDate == null || c.EndDate >= month.First.AddYears(-1))
                || db.Invoices.Any(i => i.ContractId == c.Id && i.Status == InvoiceStatus.Draft && i.Month == month.First))
            .ToListAsync(ct);

        return await db.InTransactionAsync(async () =>
        {
            var drafts = new List<Guid>();
            var removed = 0;
            foreach (var contract in contracts)
            {
                switch (await BuildAsync(db, contract, month, taxRate, ct))
                {
                    case { } id:
                        drafts.Add(id);
                        break;
                    case null when await RemoveEmptyDraftAsync(db, contract.Id, month, ct):
                        removed++;
                        break;
                }
            }

            await db.SaveChangesAsync(ct);
            return new Result(month.ToString(), drafts, removed);
        }, ct);
    }

    /// <summary>Builds the contract's draft for the month and returns its id, or null when there is nothing to bill.</summary>
    private static async Task<Guid?> BuildAsync(CrmDbContext db, Contract contract, BillingMonth month, decimal taxRate, CancellationToken ct)
    {
        var draft = await db.Invoices.Include(i => i.Lines)
            .SingleOrDefaultAsync(i => i.ContractId == contract.Id && i.Status == InvoiceStatus.Draft && i.Month == month.First, ct);

        // A rebuild starts from scratch: the hours this draft billed become unbilled again.
        if (draft is not null)
        {
            foreach (var timesheet in await db.Timesheets.Where(t => t.InvoicedBy.Contains(draft.Id)).ToListAsync(ct))
            {
                timesheet.ReleaseInvoice(draft.Id);
            }
        }

        var lineIds = contract.RateLines.Select(l => l.Id).ToList();
        var deployments = await db.Deployments
            .Where(d => lineIds.Contains(d.RateLineId) && d.Status != DeploymentStatus.Cancelled && d.StartDate <= month.Last)
            .Join(db.StaffMembers, d => d.StaffMemberId, s => s.Id, (d, s) => new { Deployment = d, s.FullName })
            .ToListAsync(ct);

        var named = deployments.Select(x => (x.Deployment, x.FullName)).ToList();
        var seats = await SeatsAsync(db, contract, month, named, ct);
        var (hours, hourDays, warnings) = await HoursAsync(db, contract, month, named, ct);
        warnings.AddRange(SeatWarnings(contract, month, named));
        var lines = InvoiceLines.Build(month, seats, hours);
        if (lines.Count == 0 && draft is not { HasManualLines: true })
        {
            return null;
        }

        if (draft is null)
        {
            draft = Invoice.Draft(contract.Id, contract.ClientId, month, taxRate);
            db.Invoices.Add(draft);
        }

        draft.ReplaceGeneratedLines(lines, warnings, taxRate);
        if (draft.Total == 0 && !draft.HasManualLines)
        {
            db.Invoices.Remove(draft);
            return null;
        }

        foreach (var (timesheet, days) in hourDays)
        {
            timesheet.MarkInvoiced(draft.Id, days);
        }

        return draft.Id;
    }

    /// <summary>Per-seat deployments active in the month whose month no issued or paid invoice has billed.</summary>
    private static async Task<List<SeatInput>> SeatsAsync(
        CrmDbContext db, Contract contract, BillingMonth month, List<(Deployment Deployment, string Name)> deployments, CancellationToken ct)
    {
        var perSeat = deployments.Where(x => Line(contract, x.Deployment).BillingModel == BillingModel.PerSeatMonthly).ToList();
        var ids = perSeat.Select(x => x.Deployment.Id).ToList();
        var billed = await db.Invoices
            .Where(i => i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.Paid)
            .SelectMany(i => i.Lines)
            .Where(l => l.DeploymentId != null && ids.Contains(l.DeploymentId.Value) && l.BilledMonth == month.First)
            .Select(l => l.DeploymentId!.Value)
            .ToListAsync(ct);

        return [.. perSeat
            .Where(x => !billed.Contains(x.Deployment.Id))
            .Select(x =>
            {
                var role = Line(contract, x.Deployment).RoleTitle;
                return new SeatInput(x.Deployment.Id, x.Name, role, x.Deployment.StartDate, x.Deployment.EndDate, SeatRates.For(contract, role));
            })];
    }

    /// <summary>
    /// Approved hours on the contract's hourly deployments that no invoice has billed, up to the end of the month (late
    /// approvals from earlier months included), each at the role's hourly rate on that day. Also warns about hours in
    /// the month still waiting for approval, and hours on days without a rate.
    /// </summary>
    private static async Task<(List<HoursInput> Hours, List<(Timesheet Timesheet, List<DateOnly> Days)> Claims, List<string> Warnings)> HoursAsync(
        CrmDbContext db, Contract contract, BillingMonth month, List<(Deployment Deployment, string Name)> deployments, CancellationToken ct)
    {
        var hourly = deployments.Where(x => Line(contract, x.Deployment).BillingModel == BillingModel.Hourly).ToDictionary(x => x.Deployment.Id);
        var ids = hourly.Keys.ToList();
        var timesheets = await db.Timesheets.Where(t => ids.Contains(t.DeploymentId) && t.WeekStart <= month.Last).ToListAsync(ct);

        var hours = new List<HoursInput>();
        var claims = new List<(Timesheet, List<DateOnly>)>();
        var unrated = 0m;
        foreach (var timesheet in timesheets)
        {
            var (deployment, name) = hourly[timesheet.DeploymentId];
            var role = Line(contract, deployment).RoleTitle;
            var days = new List<DateOnly>();
            foreach (var (day, worked) in timesheet.UnbilledDaysUpTo(month.Last))
            {
                var rate = contract.RateLines.FirstOrDefault(l =>
                    l.BillingModel == BillingModel.Hourly && string.Equals(l.RoleTitle, role, StringComparison.OrdinalIgnoreCase) && l.IsEffectiveOn(day)
                    && (contract.EndDate is not { } end || day <= end));
                if (rate is null)
                {
                    unrated += worked;
                    continue;
                }

                hours.Add(new HoursInput(deployment.Id, name, role, day, worked, rate.Rate));
                days.Add(day);
            }

            if (days.Count > 0)
            {
                claims.Add((timesheet, days));
            }
        }

        var waiting = timesheets
            .Where(t => t.Status != TimesheetStatus.Approved)
            .Sum(t => Enumerable.Range(0, 7).Where(d => t.WeekStart.AddDays(d) >= month.First && t.WeekStart.AddDays(d) <= month.Last).Sum(d => t.Hours[d]));
        var warnings = new List<string>();
        if (waiting > 0)
        {
            warnings.Add(string.Create(CultureInfo.InvariantCulture, $"{waiting:0.##} hours in {month} are not approved yet and are not on this invoice."));
        }

        if (unrated > 0)
        {
            warnings.Add(string.Create(CultureInfo.InvariantCulture, $"{unrated:0.##} approved hours fall on days with no hourly rate for the role. Add the rate to the contract."));
        }

        return (hours, claims, warnings);
    }

    /// <summary>Per-seat deployments still running after the contract ended this month: those days have no rate, so they are not billed.</summary>
    private static IEnumerable<string> SeatWarnings(Contract contract, BillingMonth month, List<(Deployment Deployment, string Name)> deployments)
    {
        if (contract.AutoRenew || contract.EndDate is not { } end || end >= month.Last || end < month.First.AddDays(-1))
        {
            yield break;
        }

        var past = deployments
            .Where(x => Line(contract, x.Deployment).BillingModel == BillingModel.PerSeatMonthly && (x.Deployment.EndDate is null || x.Deployment.EndDate > end))
            .Select(x => x.Name)
            .Order(StringComparer.Ordinal)
            .ToList();
        if (past.Count > 0)
        {
            yield return string.Create(CultureInfo.InvariantCulture,
                $"{string.Join(", ", past)} kept working after the contract ended on {end:d MMM yyyy}. Those days are not billed: extend the contract or end the deployments.");
        }
    }

    private static async Task<bool> RemoveEmptyDraftAsync(CrmDbContext db, Guid contractId, BillingMonth month, CancellationToken ct)
    {
        var draft = await db.Invoices.Include(i => i.Lines)
            .SingleOrDefaultAsync(i => i.ContractId == contractId && i.Status == InvoiceStatus.Draft && i.Month == month.First, ct);
        if (draft is null || db.Entry(draft).State == EntityState.Deleted)
        {
            return draft is not null;
        }

        db.Invoices.Remove(draft);
        return true;
    }

    private static RateLine Line(Contract contract, Deployment deployment) => contract.RateLines.Single(l => l.Id == deployment.RateLineId);
}
