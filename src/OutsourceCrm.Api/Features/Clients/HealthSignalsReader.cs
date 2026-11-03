using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Features.Invoicing;
using OutsourceCrm.Api.Features.Pipeline;
using OutsourceCrm.Api.Features.Staff;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Clients;

/// <summary>Gathers the facts client health is judged on, for many clients in a few queries.</summary>
public static class HealthSignalsReader
{
    public static async Task<Dictionary<Guid, HealthAssessment>> AssessAsync(
        CrmDbContext db, IReadOnlyCollection<Guid> clientIds, DateOnly today, DateTimeOffset now, CancellationToken ct)
    {
        var since30 = now.AddDays(-30);
        // Each target missed is a breach, so a request that missed both its first response and its resolution counts twice.
        var breaches = await db.Requests
            .Where(r => clientIds.Contains(r.ClientId) && (r.FirstResponseBreachedAt >= since30 || r.ResolutionBreachedAt >= since30))
            .GroupBy(r => r.ClientId)
            .Select(g => new { g.Key, Count = g.Count(r => r.FirstResponseBreachedAt >= since30) + g.Count(r => r.ResolutionBreachedAt >= since30) })
            .ToDictionaryAsync(g => g.Key, g => g.Count, ct);

        var overdue = await db.Invoices
            .Where(i => clientIds.Contains(i.ClientId) && i.Status == InvoiceStatus.Issued && i.DueOn < today)
            .Select(i => new { i.ClientId, i.DueOn })
            .ToListAsync(ct);

        var since90 = today.AddDays(-90);
        var exits = await db.Deployments
            .Where(d => clientIds.Contains(d.ClientId) && d.Status == DeploymentStatus.Ended && d.EndDate >= since90
                && (d.EndReason == EndReason.Resigned || d.EndReason == EndReason.Terminated))
            .GroupBy(d => d.ClientId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, ct);

        var in60 = today.AddDays(60);
        var ending = await db.Contracts
            .Where(c => clientIds.Contains(c.ClientId) && c.EndDate >= today && c.EndDate <= in60 && !c.AutoRenew)
            .Where(c => !db.Deals.Any(d => d.Kind == DealKind.Renewal && d.ContractId == c.Id && d.Stage != DealStage.Won && d.Stage != DealStage.Lost))
            .Select(c => c.ClientId)
            .Distinct()
            .ToListAsync(ct);

        var overrides = await db.Clients.Where(c => clientIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.HealthOverride, ct);

        return clientIds.ToDictionary(id => id, id => ClientHealth.Assess(
            new HealthSignals(
                breaches.GetValueOrDefault(id),
                overdue.Count(i => i.ClientId == id),
                overdue.Count(i => i.ClientId == id && i.DueOn < today.AddDays(-30)),
                exits.GetValueOrDefault(id),
                ending.Contains(id)),
            overrides.GetValueOrDefault(id), now));
    }
}
