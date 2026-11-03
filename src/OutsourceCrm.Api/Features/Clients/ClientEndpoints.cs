using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Clients;

/// <summary>Routes for clients. Slices with rules live in their own files (CreateClient, ChangeClient, ReplaceAccountTeam).</summary>
internal static class ClientEndpoints
{
    public static void MapClients(this RouteGroupBuilder api)
    {
        var clients = api.MapGroup("/clients").WithTags("Clients");
        clients.MapGet("/", ListClients).RequirePermission(Permissions.ClientsView);
        clients.MapGet("/{id:guid}", GetClient).RequirePermission(Permissions.ClientsView);
        clients.MapGet("/team-options", ListTeamOptions).RequirePermission(Permissions.ClientsManage);
        clients.MapPost("/", CreateClient.Handle).RequirePermission(Permissions.ClientsManage);
        clients.MapPatch("/{id:guid}", ChangeClient.Handle).RequirePermission(Permissions.ClientsManage);
        clients.MapPut("/{id:guid}/account-team", ReplaceAccountTeam.Handle).RequirePermission(Permissions.ClientsManage);
        clients.MapPost("/{id:guid}/health-override", OverrideHealth.Handle).RequirePermission(Permissions.ClientsManage);
    }

    public sealed record ClientListItem(
        Guid Id, string Name, ClientStatus Status, string? Industry, string? Country, PersonSummary AccountManager);

    public sealed record ClientDetail(
        Guid Id, string Name, ClientStatus Status, string? Industry, string? Country, string? Website, DateTimeOffset CreatedAt,
        PersonSummary AccountManager, IReadOnlyList<PersonSummary> AccountTeam, HealthAssessment Health);

    private static async Task<Paged<ClientListItem>> ListClients(
        [AsParameters] PageRequest page, string? search, ClientStatus? status, CrmDbContext db, CancellationToken ct)
    {
        var clients = db.Clients.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            // Name is citext, so this match ignores case.
            clients = clients.Where(c => c.Name.Contains(search.Trim()));
        }

        if (status is { } wanted)
        {
            clients = clients.Where(c => c.Status == wanted);
        }

        return await clients
            .OrderBy(c => c.Name)
            .Join(db.CompanyUsers, c => c.AccountManagerId, u => u.Id, (c, u) => new ClientListItem(
                c.Id, c.Name, c.Status, c.Industry, c.Country, new PersonSummary(u.Id, u.DisplayName, u.Email!)))
            .ToPagedAsync(page, ct);
    }

    private static async Task<Results<Ok<ClientDetail>, NotFound>> GetClient(
        Guid id, CrmDbContext db, CompanyCalendar calendar, TimeProvider clock, CancellationToken ct)
    {
        var client = await db.Clients.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct);
        if (client is null)
        {
            return TypedResults.NotFound();
        }

        var teamIds = client.AccountTeam.Select(m => m.UserId).ToList();
        var people = await db.CompanyUsers
            .Where(u => teamIds.Contains(u.Id))
            .Select(u => new PersonSummary(u.Id, u.DisplayName, u.Email!))
            .ToDictionaryAsync(p => p.Id, ct);

        var health = await HealthSignalsReader.AssessAsync(db, [client.Id], await calendar.TodayAsync(ct), clock.GetUtcNow(), ct);
        return TypedResults.Ok(new ClientDetail(
            client.Id, client.Name, client.Status, client.Industry, client.Country, client.Website, client.CreatedAt,
            people[client.AccountManagerId], [.. teamIds.Select(userId => people[userId]).OrderBy(p => p.DisplayName)], health[client.Id]));
    }

    /// <summary>Who can be an account manager or on an account team. Needs only clients.manage, unlike the users admin list.</summary>
    private static async Task<IReadOnlyList<PersonSummary>> ListTeamOptions(CrmDbContext db, CancellationToken ct) =>
        await db.CompanyUsers
            .Where(u => u.Kind == UserKind.Internal && u.IsActive)
            .OrderBy(u => u.DisplayName)
            .Select(u => new PersonSummary(u.Id, u.DisplayName, u.Email!))
            .ToListAsync(ct);
}
