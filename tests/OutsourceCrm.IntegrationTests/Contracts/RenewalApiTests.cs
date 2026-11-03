using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Contracts;

public sealed class RenewalApiTests(ApiFactory api)
{
    // Test companies use UTC, so the API's "today" is the UTC date.
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task Renewals_due_lists_contracts_ending_within_the_window_soonest_first()
    {
        var (sales, client) = await ClientWithSalesAsync();
        var in50 = await CreateContractAsync(sales, client, Today.AddYears(-1), Today.AddDays(50));
        var in20 = await CreateContractAsync(sales, client, Today.AddYears(-1), Today.AddDays(20));
        await CreateContractAsync(sales, client, Today.AddYears(-1), Today.AddDays(200));
        await CreateContractAsync(sales, client, Today.AddYears(-1), Today.AddDays(-5));
        await CreateContractAsync(sales, client, Today.AddYears(-1), endDate: null);

        var within90 = await (await sales.GetAsync("/api/contracts/renewals-due?window=90")).ShouldBeJsonAsync();
        var within30 = await (await sales.GetAsync("/api/contracts/renewals-due?window=30")).ShouldBeJsonAsync();

        within90.EnumerateArray().Select(c => c.GetProperty("id").GetGuid()).ShouldBe([in20, in50]);
        within90.EnumerateArray().First().GetProperty("daysLeft").GetInt32().ShouldBe(20);
        within30.EnumerateArray().Select(c => c.GetProperty("id").GetGuid()).ShouldBe([in20]);
        sales.Dispose();
    }

    [Fact]
    public async Task Renewals_due_accepts_only_the_30_60_and_90_day_windows()
    {
        var (sales, _) = await ClientWithSalesAsync();

        await (await sales.GetAsync("/api/contracts/renewals-due?window=45")).ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        sales.Dispose();
    }

    [Fact]
    public async Task The_renewal_job_extends_ended_auto_renew_contracts_by_their_term()
    {
        var (sales, client) = await ClientWithSalesAsync();
        var renewing = await CreateContractAsync(sales, client, new(2024, 1, 1), new(2025, 12, 31), autoRenew: true);
        var manual = await CreateContractAsync(sales, client, new(2024, 1, 1), new(2025, 12, 31), autoRenew: false);
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 30, 0, TimeSpan.Zero));

        await using (var scope = api.Services.CreateAsyncScope())
        {
            await ActivatorUtilities.CreateInstance<ContractRenewals>(scope.ServiceProvider, clock).RunAsync(TestContext.Current.CancellationToken);
        }

        (await EndDateAsync(sales, renewing)).ShouldBe("2026-12-31");
        (await EndDateAsync(sales, manual)).ShouldBe("2025-12-31");
        sales.Dispose();
    }

    [Fact]
    public async Task The_renewal_job_leaves_a_contract_alone_on_its_last_day()
    {
        var (sales, client) = await ClientWithSalesAsync();
        var contract = await CreateContractAsync(sales, client, new(2024, 1, 1), new(2025, 12, 31), autoRenew: true);
        var clock = new FakeTimeProvider(new DateTimeOffset(2025, 12, 31, 23, 0, 0, TimeSpan.Zero));

        await using (var scope = api.Services.CreateAsyncScope())
        {
            await ActivatorUtilities.CreateInstance<ContractRenewals>(scope.ServiceProvider, clock).RunAsync(TestContext.Current.CancellationToken);
        }

        (await EndDateAsync(sales, contract)).ShouldBe("2025-12-31");
        sales.Dispose();
    }

    private async Task<(ApiSession Sales, Guid Client)> ClientWithSalesAsync()
    {
        var company = await api.CreateCompanyAsync();
        var manager = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var sales = await api.SignInAsync(company, "Sales");
        return (sales, await sales.CreateClientAsync("Brightwater Logistics", manager.Id));
    }

    private static async Task<Guid> CreateContractAsync(
        ApiSession session, Guid client, DateOnly startDate, DateOnly? endDate, bool autoRenew = false)
    {
        var response = await session.PostAsync("/api/contracts", new
        {
            clientId = client, startDate, endDate, paymentTermsDays = 30, autoRenew, renewalTermMonths = 12,
        });
        return (await response.ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();
    }

    private static async Task<string?> EndDateAsync(ApiSession session, Guid contract) =>
        (await (await session.GetAsync($"/api/contracts/{contract}")).ShouldBeJsonAsync()).GetProperty("endDate").GetString();
}
