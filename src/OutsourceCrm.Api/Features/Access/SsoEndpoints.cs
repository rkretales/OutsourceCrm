using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Access;

/// <summary>
/// Sign-in through Authentik (ADR 0003). The SSO account is matched to an existing, active user by verified email;
/// nobody is created this way, and roles and permissions stay in this system.
/// </summary>
internal static class SsoEndpoints
{
    public sealed record Providers(bool Authentik);

    public static void MapSso(this RouteGroupBuilder auth)
    {
        auth.MapGet("/providers", (IOptions<AuthentikOptions> options) => TypedResults.Ok(new Providers(options.Value.IsConfigured))).AllowAnonymous();
        auth.MapGet("/sso/authentik", Challenge).AllowAnonymous();
        auth.MapGet("/sso/authentik/complete", Complete).AllowAnonymous();
    }

    /// <summary>Sends the browser to Authentik, which returns to the callback and then to <see cref="Complete"/>.</summary>
    private static Results<ChallengeHttpResult, NotFound> Challenge(IOptions<AuthentikOptions> options) =>
        options.Value.IsConfigured
            ? TypedResults.Challenge(new AuthenticationProperties { RedirectUri = "/api/auth/sso/authentik/complete" }, [AuthentikOptions.Scheme])
            : TypedResults.NotFound();

    private static async Task<RedirectHttpResult> Complete(
        HttpContext context, UserManager<AppUser> users, SignInManager<AppUser> signIn, CrmDbContext db, IOptions<AuthentikOptions> options)
    {
        const string failed = SsoRegistration.SsoFailedPath;
        if (!options.Value.IsConfigured)
        {
            return TypedResults.Redirect(failed);
        }

        var external = await context.AuthenticateAsync(IdentityConstants.ExternalScheme);
        await context.SignOutAsync(IdentityConstants.ExternalScheme);
        var email = external.Principal?.FindFirst("email")?.Value;
        var verified = external.Principal?.FindFirst("email_verified")?.Value;
        // Only a verified email may stand in for a password: anyone can type an address into their SSO profile.
        if (!external.Succeeded || string.IsNullOrWhiteSpace(email) || !string.Equals(verified, "true", StringComparison.OrdinalIgnoreCase))
        {
            return TypedResults.Redirect(failed);
        }

        var user = await users.FindByEmailAsync(email);
        if (user is null || !user.CanUseCompanySso || !await signIn.CanSignInAsync(user) || await users.IsLockedOutAsync(user))
        {
            return TypedResults.Redirect(failed);
        }

        using var _ = db.CompanyScope.Enter(user.CompanyId);
        await signIn.SignInAsync(user, isPersistent: false, authenticationMethod: AuthentikOptions.Scheme);
        return TypedResults.Redirect("/");
    }
}
