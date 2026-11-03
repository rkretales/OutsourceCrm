using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Demo;

/// <summary>One-click sign-in for the seeded demo accounts. Both endpoints answer 404 unless demo mode is on.</summary>
internal static class DemoEndpoints
{
    public static void MapDemo(this RouteGroupBuilder api)
    {
        var auth = api.MapGroup("/auth").WithTags("Auth").AllowAnonymous();
        auth.MapGet("/demo-users", ListDemoUsers);
        auth.MapPost("/demo-sign-in", DemoSignIn);
    }

    /// <summary>A demo account. <c>Company</c> is the group it is listed under: the outsourcing company, or for a portal user their client.</summary>
    public sealed record DemoUser(string Email, string DisplayName, string Role, string Company);

    public sealed record DemoSignInRequest([property: Required, EmailAddress] string Email);

    private static Results<Ok<IReadOnlyList<DemoUser>>, NotFound> ListDemoUsers(IOptions<DemoOptions> options) =>
        options.Value.Enabled
            ? TypedResults.Ok<IReadOnlyList<DemoUser>>([.. DemoAccounts.All.Select(a =>
                new DemoUser(a.Email, a.DisplayName, a.Role, a.Client is { } client ? $"{client} (client portal)" : a.Company.Name))])
            : TypedResults.NotFound();

    private static async Task<Results<NoContent, NotFound>> DemoSignIn(
        DemoSignInRequest request, IOptions<DemoOptions> options, UserManager<AppUser> users, SignInManager<AppUser> signIn,
        CrmDbContext db)
    {
        if (!options.Value.Enabled || DemoAccounts.Find(request.Email) is null
            || await users.FindByEmailAsync(request.Email) is not { } user || !await signIn.CanSignInAsync(user))
        {
            return TypedResults.NotFound();
        }

        // Signing in updates the user row, which the isolation interceptor allows only within their company.
        using var _ = db.CompanyScope.Enter(user.CompanyId);
        await signIn.SignInAsync(user, isPersistent: false);
        return TypedResults.NoContent();
    }
}
