using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Access;

internal static class AuthEndpoints
{
    public static void MapAuth(this RouteGroupBuilder api)
    {
        var auth = api.MapGroup("/auth").WithTags("Auth");

        auth.MapGet("/antiforgery", IssueAntiforgeryToken).AllowAnonymous();
        auth.MapPost("/sign-in", SignIn).AllowAnonymous();
        auth.MapPost("/sign-out", SignOut);
        auth.MapSso();

        api.MapGet("/me", GetMe).WithTags("Auth");
    }

    public sealed record AntiforgeryToken(string Token);

    public sealed record SignInRequest([property: Required, EmailAddress] string Email, [property: Required] string Password);

    public sealed record MeCompany(Guid Id, string Name, string Currency, string TimeZoneId);

    public sealed record MeClient(Guid Id, string Name);

    /// <summary>The signed-in user. <c>Client</c> is set for portal users only.</summary>
    public sealed record Me(
        Guid Id, string Email, string DisplayName, UserKind Kind, Guid? ClientId, MeCompany Company, MeClient? Client,
        IReadOnlyList<string> Permissions, DataScope DataScope);

    private static AntiforgeryToken IssueAntiforgeryToken(HttpContext context, IAntiforgery antiforgery) =>
        new(antiforgery.GetAndStoreTokens(context).RequestToken!);

    private static async Task<Results<NoContent, ProblemHttpResult>> SignIn(
        SignInRequest request, UserManager<AppUser> users, SignInManager<AppUser> signIn, CrmDbContext db)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return SignInFailed();
        }

        // Sign-in records failed attempts and lockouts on the user, which is a write to their company's data.
        using var _ = db.CompanyScope.Enter(user.CompanyId);
        var result = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            return SignInFailed();
        }

        await signIn.SignInAsync(user, isPersistent: false);
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> SignOut(SignInManager<AppUser> signIn)
    {
        await signIn.SignOutAsync();
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<Me>, UnauthorizedHttpResult>> GetMe(
        CurrentUser current, UserAccess userAccess, CrmDbContext db, CancellationToken ct)
    {
        var user = await db.CompanyUsers
            .Where(u => u.Id == current.UserId)
            .Join(db.Companies, u => u.CompanyId, c => c.Id, (u, c) => new { User = u, Company = c })
            .SingleOrDefaultAsync(ct);
        if (user is null)
        {
            return TypedResults.Unauthorized();
        }

        var access = await userAccess.GetAsync(ct);
        var (u, c) = (user.User, user.Company);
        var client = u.ClientId is { } clientId
            ? await db.Clients.Where(x => x.Id == clientId).Select(x => new MeClient(x.Id, x.Name)).SingleOrDefaultAsync(ct)
            : null;
        return TypedResults.Ok(new Me(
            u.Id, u.Email!, u.DisplayName, u.Kind, u.ClientId, new MeCompany(c.Id, c.Name, c.Currency, c.TimeZoneId), client,
            [.. access.Permissions.Order(StringComparer.Ordinal)], access.DataScope));
    }

    // One message for every failure (unknown email, wrong password, locked out, deactivated),
    // so the response never reveals which accounts exist.
    private static ProblemHttpResult SignInFailed() => TypedResults.Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Sign-in failed",
        detail: "The email or password is incorrect, or the account cannot sign in.");
}
