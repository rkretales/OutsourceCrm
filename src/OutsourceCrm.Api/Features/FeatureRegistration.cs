using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Features.Demo;

namespace OutsourceCrm.Api.Features;

/// <summary>The one place that lists every module: its services and its endpoints.</summary>
internal static class FeatureRegistration
{
    public static WebApplicationBuilder AddFeatures(this WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<CompanyProvisioning>();

        builder.Services.Configure<DemoOptions>(builder.Configuration.GetSection(DemoOptions.Section));
        builder.Services.AddScoped<DemoSeeder>();

        return builder;
    }

    public static void MapFeatures(this RouteGroupBuilder api)
    {
        api.MapAuth();
        api.MapDemo();
        api.MapRoles();
        api.MapUsers();
    }
}
