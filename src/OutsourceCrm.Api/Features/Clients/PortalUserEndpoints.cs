using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Clients;

/// <summary>Client portal users, managed by the company's staff from the client's page.</summary>
internal static class PortalUserEndpoints
{
    public static void MapPortalUsers(this RouteGroupBuilder api)
    {
        api.MapGet("/clients/portal-roles", ListPortalRoles).WithTags("Portal users").RequirePermission(Permissions.ClientsManage);
        api.MapGet("/clients/{clientId:guid}/portal-users", ListPortalUsers).WithTags("Portal users").RequirePermission(Permissions.ClientsView);
        api.MapPost("/clients/{clientId:guid}/portal-users", InvitePortalUser).WithTags("Portal users").RequirePermission(Permissions.ClientsManage);
    }

    public sealed record RoleOption(Guid Id, string Name, IReadOnlyList<string> Permissions);

    public sealed record PortalUser(Guid Id, string Email, string DisplayName, UserStatus Status, IReadOnlyList<string> Roles);

    public sealed record InvitePortalUserRequest(
        [property: Required, EmailAddress, MaxLength(256)] string Email,
        [property: Required, MaxLength(200)] string DisplayName,
        [property: Required] IReadOnlyList<Guid> RoleIds);

    internal static async Task<IReadOnlyList<RoleOption>> ListPortalRoles(CrmDbContext db, CancellationToken ct) =>
        await db.Roles.Where(r => r.Kind == UserKind.Portal).OrderBy(r => r.Name)
            .Select(r => new RoleOption(r.Id, r.Name, r.Permissions)).ToListAsync(ct);

    private static async Task<Results<Ok<IReadOnlyList<PortalUser>>, NotFound>> ListPortalUsers(Guid clientId, CrmDbContext db, CancellationToken ct)
    {
        if (!await db.Clients.AnyAsync(c => c.Id == clientId, ct))
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(await UsersOfClientAsync(db, clientId, ct));
    }

    private static async Task<Results<Created<InvitedUser>, NotFound>> InvitePortalUser(
        Guid clientId, InvitePortalUserRequest request, CrmDbContext db, UserInvitations invitations, CurrentUser current, CancellationToken ct)
    {
        if (!await db.Clients.AnyAsync(c => c.Id == clientId, ct))
        {
            return TypedResults.NotFound();
        }

        var user = AppUser.CreatePortal(current.CompanyId, clientId, request.Email.Trim(), request.DisplayName.Trim());
        var invited = await invitations.InviteAsync(user, request.RoleIds, ct);
        return TypedResults.Created($"/api/clients/{clientId}/portal-users", invited);
    }

    /// <summary>The portal users of one client with their role names. Shared by the staff view and the portal's own view.</summary>
    internal static async Task<IReadOnlyList<PortalUser>> UsersOfClientAsync(CrmDbContext db, Guid clientId, CancellationToken ct)
    {
        var users = await db.CompanyUsers.Where(u => u.ClientId == clientId).OrderBy(u => u.DisplayName).ToListAsync(ct);
        var ids = users.Select(u => u.Id).ToList();
        var roles = (await db.UserRoles.Where(ur => ids.Contains(ur.UserId))
                .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
                .ToListAsync(ct))
            .ToLookup(r => r.UserId, r => r.Name);

        return [.. users.Select(u => new PortalUser(u.Id, u.Email!, u.DisplayName, UserEndpoints.StatusOf(u), [.. roles[u.Id].Order()]))];
    }
}

/// <summary>A portal user belongs to one client; the foreign key lives with the Clients module that owns that table.</summary>
internal sealed class PortalUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder) =>
        builder.HasOne<Client>().WithMany().HasForeignKey(u => u.ClientId).OnDelete(DeleteBehavior.Restrict);
}
