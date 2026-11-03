using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Features.Clients;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Portal;

/// <summary>A Client Admin manages their own colleagues' portal access. Always limited to the signed-in user's client.</summary>
internal static class PortalColleagueEndpoints
{
    public static void MapPortalColleagues(this RouteGroupBuilder portal)
    {
        var users = portal.MapGroup("").WithTags("Portal").RequirePermission(Permissions.PortalUsersManage);
        users.MapGet("/roles", PortalUserEndpoints.ListPortalRoles);
        users.MapGet("/users", ListColleagues);
        users.MapPost("/users", InviteColleague);
    }

    public sealed record InviteColleagueRequest(
        [property: Required, EmailAddress, MaxLength(256)] string Email,
        [property: Required, MaxLength(200)] string DisplayName,
        [property: Required] IReadOnlyList<Guid> RoleIds);

    private static Task<IReadOnlyList<PortalUserEndpoints.PortalUser>> ListColleagues(CrmDbContext db, CurrentUser current, CancellationToken ct) =>
        PortalUserEndpoints.UsersOfClientAsync(db, current.ClientId!.Value, ct);

    private static async Task<Created<InvitedUser>> InviteColleague(
        InviteColleagueRequest request, UserInvitations invitations, CurrentUser current, CancellationToken ct)
    {
        var user = AppUser.CreatePortal(current.CompanyId, current.ClientId!.Value, request.Email.Trim(), request.DisplayName.Trim());
        var invited = await invitations.InviteAsync(user, request.RoleIds, ct);
        return TypedResults.Created("/api/portal/users", invited);
    }
}
