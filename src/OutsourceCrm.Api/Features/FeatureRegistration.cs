using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Features.Clients;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Features.Dashboards;
using OutsourceCrm.Api.Features.Demo;
using OutsourceCrm.Api.Features.Invoicing;
using OutsourceCrm.Api.Features.Pipeline;
using OutsourceCrm.Api.Features.Recruitment;
using OutsourceCrm.Api.Features.Requests;
using OutsourceCrm.Api.Features.Staff;
using OutsourceCrm.Api.Features.Timesheets;
using OutsourceCrm.Api.Features.Portal;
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
        builder.Services.AddScoped<UserInvitations>();
        builder.Services.AddScoped<CompanyCalendar>();

        builder.Services.Configure<JobOptions>(builder.Configuration.GetSection(JobOptions.Section));
        // Contracts renew before renewal deals are looked for, so a renewed contract is judged by its new end date.
        builder.Services.AddScoped<IHourlyJob, ContractRenewals>();
        builder.Services.AddScoped<IHourlyJob, RenewalDeals>();
        builder.Services.AddScoped<IHourlyJob, OpenAwaitingRequests>();
        builder.Services.AddScoped<IHourlyJob, DeploymentCalendar>();
        builder.Services.AddScoped<IHourlyJob, DeemedApprovals>();
        builder.Services.AddScoped<IHourlyJob, SlaWatch>();
        builder.Services.AddHostedService<HourlyJobs>();

        builder.Services.Configure<DemoOptions>(builder.Configuration.GetSection(DemoOptions.Section));
        builder.Services.AddScoped<DemoSeeder>();

        return builder;
    }

    /// <summary>
    /// <paramref name="api"/> requires a signed-in user. Session routes accept either kind of user,
    /// routes under /portal accept only portal users, and everything else only internal users.
    /// </summary>
    public static void MapFeatures(this RouteGroupBuilder api)
    {
        api.MapAuth();
        api.MapDemo();

        var portal = api.MapGroup("/portal").RequireAuthorization(UserKindPolicies.Portal);
        portal.MapPortalColleagues();
        portal.MapPortalHeadcountRequests();
        portal.MapPortalCandidates();
        portal.MapPortalTeam();
        portal.MapPortalTimesheets();
        portal.MapPortalInvoices();
        portal.MapPortalRequests();
        portal.MapPortalHome();

        var internalApi = api.MapGroup("").RequireAuthorization(UserKindPolicies.Internal);
        internalApi.MapRoles();
        internalApi.MapUsers();
        internalApi.MapClients();
        internalApi.MapContacts();
        internalApi.MapPortalUsers();
        internalApi.MapContracts();
        internalApi.MapPipeline();
        internalApi.MapHeadcountRequests();
        internalApi.MapCandidates();
        internalApi.MapApplications();
        internalApi.MapDeployments();
        internalApi.MapStaff();
        internalApi.MapTimesheets();
        internalApi.MapInvoices();
        internalApi.MapRequests();
        internalApi.MapDashboards();
    }
}
