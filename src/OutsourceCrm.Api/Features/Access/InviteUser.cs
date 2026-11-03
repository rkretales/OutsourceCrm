using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using OutsourceCrm.Api.Infrastructure.Auth;

namespace OutsourceCrm.Api.Features.Access;

/// <summary>POST /api/users: invite an internal user with roles.</summary>
internal static class InviteUser
{
    public sealed record Request(
        [property: Required, EmailAddress, MaxLength(256)] string Email,
        [property: Required, MaxLength(200)] string DisplayName,
        [property: Required] IReadOnlyList<Guid> RoleIds);

    public static async Task<Created<InvitedUser>> Handle(
        Request request, UserInvitations invitations, CurrentUser current, CancellationToken ct)
    {
        var user = AppUser.CreateInternal(current.CompanyId, request.Email.Trim(), request.DisplayName.Trim());
        var invited = await invitations.InviteAsync(user, request.RoleIds, ct);
        return TypedResults.Created($"/api/users/{invited.Id}", invited);
    }
}
