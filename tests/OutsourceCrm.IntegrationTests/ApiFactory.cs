using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OutsourceCrm.Api.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(OutsourceCrm.IntegrationTests.ApiFactory))]
[assembly: CaptureConsole]

namespace OutsourceCrm.IntegrationTests;

/// <summary>
/// One API and one PostgreSQL container for the whole test run. Tests stay independent by
/// creating their own company, so no test needs the database to be reset.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:crm", _database.GetConnectionString());
        // Tests run background jobs directly, with a fake clock, so the scheduled runs stay off.
        builder.UseSetting("Jobs:Enabled", "false");
        // Server-side errors land in the failing test's output (captured console), next to the 500 they caused.
        builder.ConfigureLogging(logging => logging.ClearProviders().AddSimpleConsole().SetMinimumLevel(LogLevel.Error));
    }

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<CrmDbContext>().Database.MigrateAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }
}
