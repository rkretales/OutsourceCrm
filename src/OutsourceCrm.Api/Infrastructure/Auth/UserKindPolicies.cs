using Microsoft.AspNetCore.Authorization;
using OutsourceCrm.Api.Features.Access;

namespace OutsourceCrm.Api.Infrastructure.Auth;

/// <summary>
/// Separates the internal API from the portal API by kind of user. Permissions already differ by kind,
/// so this is a second wall: a portal user is refused by every internal route even if a role were misconfigured.
/// </summary>
public static class UserKindPolicies
{
    public const string Internal = "InternalUser";
    public const string Portal = "PortalUser";

    public static AuthorizationBuilder AddUserKindPolicies(this AuthorizationBuilder authorization) => authorization
        .AddPolicy(Internal, policy => policy.RequireClaim(CrmClaims.Kind, nameof(UserKind.Internal)))
        .AddPolicy(Portal, policy => policy.RequireClaim(CrmClaims.Kind, nameof(UserKind.Portal)));
}
