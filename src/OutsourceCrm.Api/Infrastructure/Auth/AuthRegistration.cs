using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Infrastructure.Auth;

internal static class AuthRegistration
{
    public const string AntiforgeryHeader = "X-XSRF-TOKEN";

    /// <summary>Identity with an HTTP-only session cookie, plus header-based antiforgery for the SPA (ADR 0003).</summary>
    public static WebApplicationBuilder AddAuth(this WebApplicationBuilder builder)
    {
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<CurrentUser>();
        builder.Services.AddScoped<UserAccess>();
        builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();

        builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        builder.Services.AddAuthorizationBuilder().AddUserKindPolicies();

        builder.Services.AddIdentityCore<AppUser>(options =>
            {
                // Unique across all companies: sign-in takes only an email, with no company picker.
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = PasswordPolicy.MinimumLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<CrmDbContext>()
            .AddSignInManager<CrmSignInManager>()
            .AddClaimsPrincipalFactory<CrmClaimsPrincipalFactory>()
            .AddDefaultTokenProviders();

        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = ".OutsourceCrm.Session";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.SlidingExpiration = true;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            // An API answers with status codes, not redirects to a login page;
            // the status-code middleware turns the empty responses into ProblemDetails.
            options.Events.OnRedirectToLogin = context => SetStatus(context, StatusCodes.Status401Unauthorized);
            options.Events.OnRedirectToAccessDenied = context => SetStatus(context, StatusCodes.Status403Forbidden);
        });

        // Deactivating a user changes their security stamp. Checking it on every request ends their open sessions at once;
        // it costs one indexed lookup, which the per-request permission load already pays for.
        builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);

        builder.Services.AddAntiforgery(options =>
        {
            options.HeaderName = AntiforgeryHeader;
            options.Cookie.Name = ".OutsourceCrm.Antiforgery";
            options.Cookie.SameSite = SameSiteMode.Strict;
        });

        return builder;
    }

    /// <summary>
    /// Validates the antiforgery header on every state-changing <c>/api</c> request. The built-in
    /// antiforgery middleware only covers form posts, and this API takes JSON.
    /// </summary>
    public static IApplicationBuilder UseApiAntiforgery(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        var request = context.Request;
        var isSafe = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method);
        if (!isSafe && request.Path.StartsWithSegments("/api"))
        {
            var antiforgery = context.RequestServices.GetRequiredService<IAntiforgery>();
            if (!await antiforgery.IsRequestValidAsync(context))
            {
                await Results.Problem(
                        statusCode: StatusCodes.Status400BadRequest,
                        title: "Missing or invalid antiforgery token",
                        detail: $"Send the token from GET /api/auth/antiforgery in the {AntiforgeryHeader} header.")
                    .ExecuteAsync(context);
                return;
            }
        }

        await next(context);
    });

    private static Task SetStatus(RedirectContext<CookieAuthenticationOptions> context, int status)
    {
        context.Response.StatusCode = status;
        return Task.CompletedTask;
    }
}

/// <summary>Refuses sign-in for deactivated users, whichever way they sign in.</summary>
internal sealed class CrmSignInManager(
    UserManager<AppUser> userManager,
    IHttpContextAccessor contextAccessor,
    IUserClaimsPrincipalFactory<AppUser> claimsFactory,
    IOptions<IdentityOptions> optionsAccessor,
    ILogger<SignInManager<AppUser>> logger,
    IAuthenticationSchemeProvider schemes,
    IUserConfirmation<AppUser> confirmation)
    : SignInManager<AppUser>(userManager, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation)
{
    public override async Task<bool> CanSignInAsync(AppUser user) => user.IsActive && await base.CanSignInAsync(user);
}

/// <summary>Adds the company, user kind and (for portal users) client to the session cookie.</summary>
internal sealed class CrmClaimsPrincipalFactory(UserManager<AppUser> userManager, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<AppUser>(userManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(CrmClaims.CompanyId, user.CompanyId.ToString()));
        identity.AddClaim(new Claim(CrmClaims.Kind, user.Kind.ToString()));
        if (user.ClientId is { } clientId)
        {
            identity.AddClaim(new Claim(CrmClaims.ClientId, clientId.ToString()));
        }

        return identity;
    }
}
