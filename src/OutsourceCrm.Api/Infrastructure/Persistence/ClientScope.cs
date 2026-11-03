using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure.Auth;

namespace OutsourceCrm.Api.Infrastructure.Persistence;

/// <summary>Marks an entity that belongs to one client, so the data scope applies to it (ADR 0002).</summary>
public interface IClientOwned
{
    Guid ClientId { get; }
}

/// <summary>Which clients the current unit of work may see within its company.</summary>
public enum ClientAccess
{
    /// <summary>Nothing: a signed-in request whose access has not been resolved. Fails closed.</summary>
    None,

    /// <summary>Clients whose account team includes the user.</summary>
    Assigned,

    /// <summary>The portal user's own client.</summary>
    OwnClient,

    /// <summary>Every client in the company.</summary>
    All,
}

/// <summary>
/// The data scope of the current request, applied by a query filter on <c>Client</c> and on every
/// <see cref="IClientOwned"/> entity. It fails closed: nothing is visible until either
/// <see cref="ResolveClientScopeFilter"/> resolves a signed-in user's scope, or system code (seeding,
/// jobs) explicitly enters a company, which then sees all of that company's clients.
/// </summary>
public sealed class ClientScope(CurrentUser currentUser, CompanyScope companyScope)
{
    private ClientAccess? _resolved;

    public ClientAccess Access => _resolved ?? (companyScope.IsEntered ? ClientAccess.All : ClientAccess.None);

    public Guid? UserId => currentUser.IsAuthenticated ? currentUser.UserId : null;

    public Guid? ClientId => currentUser.IsAuthenticated ? currentUser.ClientId : null;

    public void Resolve(UserKind kind, DataScope dataScope) => _resolved = kind switch
    {
        UserKind.Portal => ClientAccess.OwnClient,
        _ when dataScope == DataScope.All => ClientAccess.All,
        _ => ClientAccess.Assigned,
    };
}

/// <summary>Resolves the signed-in user's data scope before any endpoint on the group queries client data.</summary>
internal sealed class ResolveClientScopeFilter(ClientScope scope, UserAccess access, CurrentUser currentUser) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (currentUser.IsAuthenticated)
        {
            var effective = await access.GetAsync(context.HttpContext.RequestAborted);
            scope.Resolve(currentUser.Kind, effective.DataScope);
        }

        return await next(context);
    }
}
