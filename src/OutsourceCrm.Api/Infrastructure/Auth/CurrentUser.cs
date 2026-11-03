using System.Security.Claims;
using OutsourceCrm.Api.Features.Access;

namespace OutsourceCrm.Api.Infrastructure.Auth;

/// <summary>Claim types this system adds to the session cookie.</summary>
public static class CrmClaims
{
    public const string CompanyId = "crm:company";
    public const string Kind = "crm:kind";
    public const string ClientId = "crm:client";
}

/// <summary>
/// Who is making the current request, read from the session cookie. Outside a request (migrations,
/// background jobs) there is no user and <see cref="IsAuthenticated"/> is false.
/// </summary>
public sealed class CurrentUser(IHttpContextAccessor accessor)
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid UserId => ReadGuid(ClaimTypes.NameIdentifier);

    public Guid CompanyId => ReadGuid(CrmClaims.CompanyId);

    public UserKind Kind => Enum.Parse<UserKind>(Read(CrmClaims.Kind));

    public Guid? ClientId => Principal?.FindFirstValue(CrmClaims.ClientId) is { } value ? Guid.Parse(value) : null;

    private string Read(string type) =>
        Principal?.FindFirstValue(type) ?? throw new InvalidOperationException($"The current request has no '{type}' claim.");

    private Guid ReadGuid(string type) => Guid.Parse(Read(type));
}
