using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Clients;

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
        clients.MapPut("/{id:guid}/account-team", ReplaceAccountTeam).RequirePermission(Permissions.ClientsManage);
    }

    public sealed record PersonSummary(Guid Id, string DisplayName, string Email);

    public sealed record ClientListItem(
        Guid Id, string Name, ClientStatus Status, string? Industry, string? Country, PersonSummary AccountManager);

    public sealed record ClientDetail(
        Guid Id, string Name, ClientStatus Status, string? Industry, string? Country, string? Website, DateTimeOffset CreatedAt,
        PersonSummary AccountManager, IReadOnlyList<PersonSummary> AccountTeam);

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

    private static async Task<Results<Ok<ClientDetail>, NotFound>> GetClient(Guid id, CrmDbContext db, CancellationToken ct)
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

        return TypedResults.Ok(new ClientDetail(
            client.Id, client.Name, client.Status, client.Industry, client.Country, client.Website, client.CreatedAt,
            people[client.AccountManagerId], [.. teamIds.Select(userId => people[userId]).OrderBy(p => p.DisplayName)]));
    }

    public sealed record AccountTeamRequest([property: Required] IReadOnlyList<Guid> UserIds);

    /// <summary>Sets who is on the account team. The account manager is always kept, whether listed or not.</summary>
    private static async Task<Results<NoContent, NotFound>> ReplaceAccountTeam(
        Guid id, AccountTeamRequest request, CrmDbContext db, CancellationToken ct)
    {
        var client = await db.Clients.SingleOrDefaultAsync(c => c.Id == id, ct);
        if (client is null)
        {
            return TypedResults.NotFound();
        }

        await EnsureInternalUsersAsync(db, request.UserIds, "userIds", ct);
        client.ReplaceTeam(request.UserIds);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }

    /// <summary>Who can be an account manager or on an account team. Needs only clients.manage, unlike the users admin list.</summary>
    private static async Task<IReadOnlyList<PersonSummary>> ListTeamOptions(CrmDbContext db, CancellationToken ct) =>
        await db.CompanyUsers
            .Where(u => u.Kind == UserKind.Internal && u.IsActive)
            .OrderBy(u => u.DisplayName)
            .Select(u => new PersonSummary(u.Id, u.DisplayName, u.Email!))
            .ToListAsync(ct);

    /// <summary>The account manager and team members must be active internal users of the company.</summary>
    internal static async Task EnsureInternalUsersAsync(CrmDbContext db, IReadOnlyCollection<Guid> userIds, string field, CancellationToken ct)
    {
        var found = await db.CompanyUsers.CountAsync(u => userIds.Contains(u.Id) && u.Kind == UserKind.Internal && u.IsActive, ct);
        if (found != userIds.Distinct().Count())
        {
            throw new FieldValidationException(field, ["Choose active internal users of this company."]);
        }
    }

    internal static Task<bool> NameTakenAsync(CrmDbContext db, string name, Guid? exceptId, CancellationToken ct)
    {
        var trimmed = name.Trim();
        // Uniqueness spans the whole company, so it must see clients outside the user's data scope too.
        return db.Clients.IgnoreQueryFilters([CrmDbContext.ClientFilter]).AnyAsync(c => c.Name == trimmed && c.Id != exceptId, ct);
    }

    internal static ProblemHttpResult NameConflict(string name) => TypedResults.Problem(
        statusCode: StatusCodes.Status409Conflict, title: "Client name in use", detail: $"A client called \"{name.Trim()}\" already exists.");
}
