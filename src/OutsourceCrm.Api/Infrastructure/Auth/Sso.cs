using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace OutsourceCrm.Api.Infrastructure.Auth;

/// <summary>Authentik as an optional OpenID Connect sign-in (ADR 0003). Without <see cref="Authority"/> it is simply off.</summary>
public sealed class AuthentikOptions
{
    public const string Section = "Authentik";
    public const string Scheme = "authentik";

    /// <summary>The provider's issuer, such as http://localhost:9000/application/o/outsourcecrm/.</summary>
    public string? Authority { get; set; }

    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Authority) && !string.IsNullOrWhiteSpace(ClientId);
}

internal static class SsoRegistration
{
    public const string CallbackPath = "/api/auth/sso/authentik/callback";
    public const string SsoFailedPath = "/sign-in?sso=failed";

    /// <summary>
    /// Adds the Authentik scheme when it is configured. The provider's answer lands in Identity's external cookie;
    /// the completion endpoint then links it to an existing user by verified email and issues the normal session.
    /// </summary>
    public static WebApplicationBuilder AddSso(this WebApplicationBuilder builder)
    {
        var options = builder.Configuration.GetSection(AuthentikOptions.Section).Get<AuthentikOptions>() ?? new AuthentikOptions();
        builder.Services.Configure<AuthentikOptions>(builder.Configuration.GetSection(AuthentikOptions.Section));
        if (!options.IsConfigured)
        {
            return builder;
        }

        builder.Services.AddAuthentication().AddOpenIdConnect(AuthentikOptions.Scheme, "Company SSO", oidc =>
        {
            oidc.Authority = options.Authority;
            oidc.ClientId = options.ClientId;
            oidc.ClientSecret = options.ClientSecret;
            oidc.SignInScheme = IdentityConstants.ExternalScheme;
            oidc.ResponseType = OpenIdConnectResponseType.Code;
            oidc.CallbackPath = CallbackPath;
            oidc.Scope.Clear();
            oidc.Scope.Add("openid");
            oidc.Scope.Add("email");
            oidc.Scope.Add("profile");
            oidc.GetClaimsFromUserInfoEndpoint = true;
            oidc.MapInboundClaims = false;
            // A local Authentik runs on plain HTTP; anywhere else the provider must use HTTPS.
            oidc.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
            // A refusal from the provider (or a stale callback) is a failed sign-in, not a server error.
            oidc.Events.OnRemoteFailure = context =>
            {
                context.Response.Redirect(SsoFailedPath);
                context.HandleResponse();
                return Task.CompletedTask;
            };
        });
        return builder;
    }
}
