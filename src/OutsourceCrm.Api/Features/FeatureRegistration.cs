using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Features.Clients;
using OutsourceCrm.Api.Features.Demo;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;

namespace OutsourceCrm.Api.Features;

/// <summary>The one place that lists every module: its services and its endpoints.</summary>
internal static class FeatureRegistration
{
    public static WebApplicationBuilder AddFeatures(this WebApplicationBuilder builder)
    {
        builder.Services.Configure<AppOptions>(builder.Configuration.GetSection(AppOptions.Section));
        builder.Services.AddScoped<CompanyProvisioning>();

        builder.Services.Configure<DemoOptions>(builder.Configuration.GetSection(DemoOptions.Section));
        builder.Services.AddScoped<DemoSeeder>();

        return builder;
    }

    /// <summary>
    /// <paramref name="api"/> requires a signed-in user. Session routes accept either kind of user;
    /// everything else is internal-only, and portal routes (under /portal) will be portal-only.
    /// </summary>
    public static void MapFeatures(this RouteGroupBuilder api)
    {
        api.MapAuth();
        api.MapDemo();

        var internalApi = api.MapGroup("").RequireAuthorization(UserKindPolicies.Internal);
        internalApi.MapRoles();
        internalApi.MapUsers();
        internalApi.MapClients();
        internalApi.MapContacts();
    }
}
