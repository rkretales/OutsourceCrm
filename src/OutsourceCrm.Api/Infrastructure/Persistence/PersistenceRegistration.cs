using Microsoft.EntityFrameworkCore;

namespace OutsourceCrm.Api.Infrastructure.Persistence;

internal static class PersistenceRegistration
{
    public const string ConnectionName = "crm";

    /// <summary>
    /// Registers <see cref="CrmDbContext"/> without pooling: its query filters read the signed-in
    /// user's company, which is per request, so a pooled context would carry the wrong one.
    /// </summary>
    public static WebApplicationBuilder AddPersistence(this WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<CompanyScope>();
        builder.Services.AddScoped<ClientScope>();
        builder.Services.AddSingleton<CompanyIsolationInterceptor>();
        builder.Services.AddDbContext<CrmDbContext>((services, options) => options
            .UseNpgsql(builder.Configuration.GetConnectionString(ConnectionName))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(services.GetRequiredService<CompanyIsolationInterceptor>()));
        builder.EnrichNpgsqlDbContext<CrmDbContext>();
        return builder;
    }

    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<CrmDbContext>().Database.MigrateAsync();
    }
}
