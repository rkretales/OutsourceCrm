using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Requests;

/// <summary>One SLA target as it stands now: the state, time counted, the target, and when it was breached.</summary>
public sealed record SlaView(SlaState State, double ElapsedHours, double TargetHours, DateTimeOffset? BreachedAt);

public sealed record RequestListItem(
    Guid Id, string Title, Guid ClientId, string ClientName, RequestCategory Category, RequestPriority Priority, RequestStatus Status,
    PersonSummary? Assignee, DateTimeOffset CreatedAt, SlaView FirstResponse, SlaView Resolution);

public sealed record MessageView(Guid Id, string AuthorName, bool FromCompany, bool IsInternalNote, string Body, DateTimeOffset At);

public sealed record RequestDetail(
    Guid Id, string Title, Guid ClientId, string ClientName, RequestCategory Category, RequestPriority Priority, RequestStatus Status,
    PersonSummary? Assignee, DateTimeOffset CreatedAt, SlaView FirstResponse, SlaView Resolution, IReadOnlyList<MessageView> Messages,
    IReadOnlyList<StatusChange> History);

/// <summary>Requests with names and SLA readings. The portal uses the same shapes with internal notes removed.</summary>
public static class RequestViews
{
    public static async Task<Paged<RequestListItem>> PageAsync(
        IQueryable<ClientRequest> requests, CrmDbContext db, PageRequest page, DateTimeOffset now, CancellationToken ct)
    {
        var rows = await requests.Include(r => r.History).ToPagedAsync(page, ct);
        var names = await NamesAsync(db, rows.Items, ct);
        var targets = await SlaPolicy.OverridesAsync(db, [.. rows.Items.Select(r => r.ClientId).Distinct()], now, ct);
        return new Paged<RequestListItem>(
            [.. rows.Items.Select(r =>
            {
                var (first, resolution) = SlaPolicy.Read(r, targets.GetValueOrDefault(r.ClientId, []), now);
                return new RequestListItem(
                    r.Id, r.Title, r.ClientId, names.Clients[r.ClientId], r.Category, r.Priority, r.Status, Person(names, r.AssigneeId), r.CreatedAt,
                    first, resolution);
            })],
            rows.Page, rows.PageSize, rows.Total);
    }

    public static async Task<RequestDetail?> FindAsync(
        IQueryable<ClientRequest> requests, CrmDbContext db, DateTimeOffset now, bool includeInternalNotes, CancellationToken ct)
    {
        if (await requests.Include(r => r.History).Include(r => r.Messages).SingleOrDefaultAsync(ct) is not { } request)
        {
            return null;
        }

        var names = await NamesAsync(db, [request], ct);
        var overrides = await SlaPolicy.OverridesAsync(db, [request.ClientId], now, ct);
        var (first, resolution) = SlaPolicy.Read(request, overrides.GetValueOrDefault(request.ClientId, []), now);
        return new RequestDetail(
            request.Id, request.Title, request.ClientId, names.Clients[request.ClientId], request.Category, request.Priority, request.Status,
            Person(names, request.AssigneeId), request.CreatedAt, first, resolution,
            [.. request.Messages.Where(m => includeInternalNotes || !m.IsInternalNote).OrderBy(m => m.At)
                .Select(m => new MessageView(m.Id, names.People.GetValueOrDefault(m.AuthorId)?.DisplayName ?? "Someone", m.FromCompany, m.IsInternalNote, m.Body, m.At))],
            [.. request.History]);
    }

    private sealed record Names(Dictionary<Guid, string> Clients, Dictionary<Guid, PersonSummary> People);

    private static async Task<Names> NamesAsync(CrmDbContext db, IReadOnlyList<ClientRequest> requests, CancellationToken ct)
    {
        var clientIds = requests.Select(r => r.ClientId).Distinct().ToList();
        var peopleIds = requests.SelectMany(r => r.Messages.Select(m => m.AuthorId)).Concat(requests.Where(r => r.AssigneeId != null).Select(r => r.AssigneeId!.Value))
            .Distinct().ToList();
        var clients = await db.Clients.Where(c => clientIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        var people = await db.CompanyUsers.Where(u => peopleIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => new PersonSummary(u.Id, u.DisplayName, u.Email!), ct);
        return new Names(clients, people);
    }

    private static PersonSummary? Person(Names names, Guid? id) => id is { } value ? names.People.GetValueOrDefault(value) : null;
}

/// <summary>Which SLA targets apply to a request, and its readings now.</summary>
public static class SlaPolicy
{
    /// <summary>Each client's overrides, from its most recently started contract that is active now and sets any.</summary>
    public static async Task<Dictionary<Guid, IReadOnlyList<SlaOverride>>> OverridesAsync(
        CrmDbContext db, List<Guid> clientIds, DateTimeOffset now, CancellationToken ct)
    {
        var contracts = await db.Contracts.AsNoTracking().Where(c => clientIds.Contains(c.ClientId)).ToListAsync(ct);
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        return contracts
            .Where(c => c.StatusOn(today) == ContractStatus.Active && c.SlaOverrides.Count > 0)
            .GroupBy(c => c.ClientId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(c => c.StartDate).First().SlaOverrides);
    }

    /// <summary>Targets follow the current priority but count from creation, so a downgrade cannot hide time already spent.</summary>
    public static (SlaView FirstResponse, SlaView Resolution) Read(ClientRequest request, IReadOnlyList<SlaOverride> overrides, DateTimeOffset now)
    {
        var targets = SlaTargets.For(request.Priority, overrides);
        var first = SlaClock.FirstResponse(request.History, request.FirstPublicReplyAt, now, targets.FirstResponse);
        var resolution = SlaClock.Resolution(request.History, now, targets.Resolution);
        return (
            View(first, targets.FirstResponse, request.FirstResponseBreachedAt),
            View(resolution, targets.Resolution, request.ResolutionBreachedAt));
    }

    private static SlaView View(SlaReading reading, SlaTarget target, DateTimeOffset? recordedBreach) =>
        new(reading.State, Math.Round(reading.Elapsed.TotalHours, 2), target.Duration.TotalHours, recordedBreach ?? (reading.State is SlaState.Breached or SlaState.Missed ? reading.BreachedAt : null));
}
