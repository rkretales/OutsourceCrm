using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Features.Staff;
using OutsourceCrm.Api.Features.Timesheets;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.IntegrationTests.Support;

/// <summary>A client with a contract, and the means to place staff with it through the real hiring flow.</summary>
public sealed class Placements(WebApplicationFactory<Program> api, Company company, ApiSession admin, Guid client, ApiSession portal)
{
    public static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    public Company Company { get; } = company;
    public ApiSession Admin { get; } = admin;
    public Guid Client { get; } = client;

    /// <summary>A Client Manager of <see cref="Client"/>, signed in to the portal.</summary>
    public ApiSession Portal { get; } = portal;

    /// <summary>Sets up a company, an admin, a client with a year's per-seat contract for <paramref name="roles"/>, and a portal user.</summary>
    public static Task<Placements> StartAsync(WebApplicationFactory<Program> api, params string[] roles) => StartAsync(api, "PerSeatMonthly", roles);

    /// <summary>As <see cref="StartAsync(WebApplicationFactory{Program}, string[])"/>, with the roles billed by the hour.</summary>
    public static Task<Placements> StartHourlyAsync(WebApplicationFactory<Program> api, params string[] roles) => StartAsync(api, "Hourly", roles);

    private static async Task<Placements> StartAsync(WebApplicationFactory<Program> api, string billingModel, string[] roles)
    {
        var company = await api.CreateCompanyAsync();
        var admin = await api.SignInAsync(company, "Admin");
        var manager = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var client = await admin.CreateClientAsync("Brightwater Logistics", manager.Id);
        (await admin.PostAsync("/api/contracts", new
        {
            clientId = client, startDate = Today.AddYears(-1), endDate = Today.AddYears(1), paymentTermsDays = 30, autoRenew = false,
            rateLines = (roles.Length == 0 ? ["Support Agent"] : roles)
                .Select(r => new { roleTitle = r, billingModel, rate = billingModel == "Hourly" ? 18.5m : 1900m, effectiveFrom = Today.AddYears(-1) }),
        })).StatusCode.ShouldBe(HttpStatusCode.Created);
        return new Placements(api, company, admin, client, await api.SignInPortalUserAsync(admin, client, "Client Manager"));
    }

    /// <summary>Hires a new candidate into <paramref name="role"/> from <paramref name="start"/>. Returns the staff member and deployment.</summary>
    public async Task<(Guid StaffMember, Guid Deployment)> PlaceAsync(string name, DateOnly start, string role = "Support Agent")
    {
        var request = (await (await Admin.PostAsync("/api/headcount-requests", new { clientId = Client, roleTitle = role, positions = 1 }))
            .ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();
        var candidate = (await (await Admin.PostAsync("/api/candidates", new { fullName = name, email = $"{Guid.NewGuid():N}@people.example" }))
            .ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();
        var application = (await (await Admin.PostAsync($"/api/headcount-requests/{request}/applications", new { candidateId = candidate }))
            .ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();
        await Admin.PostAsync($"/api/applications/{application}/stage", new { stage = "SubmittedToClient" });
        await Portal.PostAsync($"/api/portal/applications/{application}/approve", new { });
        await Admin.PostAsync($"/api/applications/{application}/stage", new { stage = "Offer" });
        var hired = await (await Admin.PostAsync($"/api/applications/{application}/hire", new { startDate = start })).ShouldBeJsonAsync();
        return (hired.GetProperty("staffMemberId").GetGuid(), hired.GetProperty("deploymentId").GetGuid());
    }

    /// <summary>Runs the deployment calendar job as if it were <paramref name="day"/>.</summary>
    public async Task CatchUpDeploymentsAsync(DateOnly day)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var clock = new FakeTimeProvider(new DateTimeOffset(day.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero));
        await ActivatorUtilities.CreateInstance<DeploymentCalendar>(scope.ServiceProvider, clock).RunAsync(CancellationToken.None);
    }

    /// <summary>Runs the deemed-approval job as if it were <paramref name="moment"/>.</summary>
    public async Task DeemApprovalsAsync(DateTimeOffset moment)
    {
        await using var scope = api.Services.CreateAsyncScope();
        await ActivatorUtilities.CreateInstance<DeemedApprovals>(scope.ServiceProvider, new FakeTimeProvider(moment)).RunAsync(CancellationToken.None);
    }

    /// <summary>
    /// Moves a deployment's start into the past and makes it Active, as if it had been running since
    /// <paramref name="start"/>. Hires can only start today or later, so this is the one way to arrange past work.
    /// </summary>
    public async Task BackdateAsync(Guid deployment, DateOnly start)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
        await db.Deployments.IgnoreQueryFilters()
            .Where(d => d.Id == deployment)
            .ExecuteUpdateAsync(set => set.SetProperty(d => d.StartDate, start).SetProperty(d => d.Status, DeploymentStatus.Active));
    }

    /// <summary>Moves an issued invoice's due date into the past, as if the client had not paid in time.</summary>
    public async Task MakeOverdueAsync(Guid invoice, int daysOverdue)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
        await db.Invoices.IgnoreQueryFilters()
            .Where(i => i.Id == invoice)
            .ExecuteUpdateAsync(set => set.SetProperty(i => i.DueOn, Today.AddDays(-daysOverdue)));
    }
}
