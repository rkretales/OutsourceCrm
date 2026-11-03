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

/// <summary>Who a request view is for. The client sees neither internal notes nor who at the company holds the request.</summary>
public enum RequestAudience
{
    Company,
    Client,
}

/// <summary>Requests with names and SLA readings. The portal uses the same shapes, trimmed for the client.</summary>
public static class RequestViews
{
    public static async Task<Paged<RequestListItem>> PageAsync(
        IQueryable<ClientRequest> requests, CrmDbContext db, PageRequest page, DateTimeOffset now, RequestAudience audience, CancellationToken ct)
    {
        var rows = await requests.Include(r => r.History).ToPagedAsync(page, ct);
        var names = await NamesAsync(db, rows.Items, ct);
        var policy = await SlaPolicy.LoadAsync(db, rows.Items, ct);
        return new Paged<RequestListItem>(
            [.. rows.Items.Select(r =>
            {
                var (first, resolution) = policy.Read(r, now);
                return new RequestListItem(
                    r.Id, r.Title, r.ClientId, names.Clients[r.ClientId], r.Category, r.Priority, r.Status, Assignee(names, r, audience), r.CreatedAt,
                    first, resolution);
            })],
            rows.Page, rows.PageSize, rows.Total);
    }

    public static async Task<RequestDetail?> FindAsync(
        IQueryable<ClientRequest> requests, CrmDbContext db, DateTimeOffset now, RequestAudience audience, CancellationToken ct)
    {
        if (await requests.Include(r => r.History).Include(r => r.Messages).SingleOrDefaultAsync(ct) is not { } request)
        {
            return null;
        }

        var names = await NamesAsync(db, [request], ct);
        var policy = await SlaPolicy.LoadAsync(db, [request], ct);
        var (first, resolution) = policy.Read(request, now);
        return new RequestDetail(
            request.Id, request.Title, request.ClientId, names.Clients[request.ClientId], request.Category, request.Priority, request.Status,
            Assignee(names, request, audience), request.CreatedAt, first, resolution,
            [.. request.Messages.Where(m => audience == RequestAudience.Company || !m.IsInternalNote).OrderBy(m => m.At)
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

    private static PersonSummary? Assignee(Names names, ClientRequest request, RequestAudience audience) =>
        audience == RequestAudience.Company && request.AssigneeId is { } id ? names.People.GetValueOrDefault(id) : null;
}

/// <summary>
/// Which SLA targets apply to requests, and their readings. A request keeps the targets of the client's contract in force
/// on the day it was raised (in the company's time zone), so a contract ending or renewing later never rewrites its results.
/// </summary>
public sealed class SlaPolicy
{
    private readonly ILookup<Guid, Contract> _contracts;
    private readonly TimeZoneInfo _zone;

    private SlaPolicy(ILookup<Guid, Contract> contracts, TimeZoneInfo zone)
    {
        _contracts = contracts;
        _zone = zone;
    }

    /// <summary>Loads the contracts of the clients these requests belong to.</summary>
    public static async Task<SlaPolicy> LoadAsync(CrmDbContext db, IReadOnlyCollection<ClientRequest> requests, CancellationToken ct)
    {
        var clientIds = requests.Select(r => r.ClientId).Distinct().ToList();
        var contracts = clientIds.Count == 0 ? [] : await db.Contracts.AsNoTracking().Where(c => clientIds.Contains(c.ClientId)).ToListAsync(ct);
        return new SlaPolicy(contracts.ToLookup(c => c.ClientId), await CompanyCalendar.TimeZoneAsync(db, ct));
    }

    /// <summary>The overrides of the most recently started contract in force on <paramref name="raisedOn"/> that sets any. Pure.</summary>
    public static IReadOnlyList<SlaOverride> OverridesOn(IEnumerable<Contract> clientContracts, DateOnly raisedOn) =>
        clientContracts
            .Where(c => c.StatusOn(raisedOn) == ContractStatus.Active && c.SlaOverrides.Count > 0)
            .OrderByDescending(c => c.StartDate)
            .FirstOrDefault()?.SlaOverrides ?? [];

    /// <summary>Targets follow the current priority but count from creation, so a downgrade cannot hide time already spent.</summary>
    public SlaTargets TargetsFor(ClientRequest request) =>
        SlaTargets.For(request.Priority, OverridesOn(_contracts[request.ClientId], DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(request.CreatedAt, _zone).DateTime)));

    public (SlaView FirstResponse, SlaView Resolution) Read(ClientRequest request, DateTimeOffset now)
    {
        var targets = TargetsFor(request);
        var first = SlaClock.FirstResponse(request.History, request.FirstPublicReplyAt, now, targets.FirstResponse);
        var resolution = SlaClock.Resolution(request.History, now, targets.Resolution);
        return (
            View(first, targets.FirstResponse, request.FirstResponseBreachedAt),
            View(resolution, targets.Resolution, request.ResolutionBreachedAt));
    }

    private static SlaView View(SlaReading reading, SlaTarget target, DateTimeOffset? recordedBreach) =>
        new(reading.State, Math.Round(reading.Elapsed.TotalHours, 2), target.Duration.TotalHours, recordedBreach ?? (reading.State is SlaState.Breached or SlaState.Missed ? reading.BreachedAt : null));
}
