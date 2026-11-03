using System.Globalization;
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using OutsourceCrm.Api.Features.Pipeline;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Pipeline;

public sealed class DealOutcomeTests(ApiFactory api)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task Winning_a_new_client_deal_makes_the_prospect_a_client_and_asks_for_staff_awaiting_a_contract()
    {
        var (sales, owner) = await SalesAsync();
        var prospect = await sales.CreateClientAsync("Tallis Education", owner, status: "Prospect");
        var deal = await OpenDealAsync(sales, prospect, owner, "NewClient", seats: 6, role: "Customer Support Agent");

        var won = await (await sales.PostAsync($"/api/deals/{deal}/win", new { })).ShouldBeJsonAsync();

        var request = won.GetProperty("headcountRequest");
        request.GetProperty("status").GetString().ShouldBe("AwaitingContract");
        request.GetProperty("positions").GetInt32().ShouldBe(6);
        request.GetProperty("roleTitle").GetString().ShouldBe("Customer Support Agent");
        var client = await (await sales.GetAsync($"/api/clients/{prospect}")).ShouldBeJsonAsync();
        client.GetProperty("status").GetString().ShouldBe("Active");
        var detail = await (await sales.GetAsync($"/api/deals/{deal}")).ShouldBeJsonAsync();
        (detail.GetProperty("stage").GetString(), detail.GetProperty("closedOn").GetString()).ShouldBe(("Won", Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        sales.Dispose();
    }

    [Fact]
    public async Task Winning_an_expansion_covered_by_the_rate_card_opens_the_request_on_that_rate()
    {
        var (sales, owner) = await SalesAsync();
        var client = await sales.CreateClientAsync("Halden Insurance", owner);
        var contract = await (await sales.PostAsync("/api/contracts", new
        {
            clientId = client, startDate = Today.AddMonths(-6), endDate = Today.AddMonths(6), paymentTermsDays = 30, autoRenew = false,
            rateLines = new[] { new { roleTitle = "Claims Processor", billingModel = "PerSeatMonthly", rate = 2250m, effectiveFrom = Today.AddMonths(-6) } },
        })).ShouldBeJsonAsync(HttpStatusCode.Created);
        var rateLine = (await (await sales.GetAsync($"/api/contracts/{contract.GetProperty("id").GetGuid()}")).ShouldBeJsonAsync())
            .GetProperty("rateLines")[0].GetProperty("id").GetGuid();
        var deal = await OpenDealAsync(sales, client, owner, "Expansion", seats: 3, role: "claims processor");

        var won = await (await sales.PostAsync($"/api/deals/{deal}/win", new { })).ShouldBeJsonAsync();

        var request = won.GetProperty("headcountRequest");
        request.GetProperty("status").GetString().ShouldBe("Open");
        request.GetProperty("rateLineId").GetGuid().ShouldBe(rateLine);
        sales.Dispose();
    }

    [Fact]
    public async Task Losing_a_deal_needs_a_reason_and_records_it()
    {
        var (sales, owner) = await SalesAsync();
        var prospect = await sales.CreateClientAsync("Orchard Lane Foods", owner, status: "Prospect");
        var deal = await OpenDealAsync(sales, prospect, owner, "NewClient");

        var blank = await sales.PostAsync($"/api/deals/{deal}/lose", new { reason = " " });
        (await sales.PostAsync($"/api/deals/{deal}/lose", new { reason = "Chose an in-house team" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await blank.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("reason", out _).ShouldBeTrue();
        var detail = await (await sales.GetAsync($"/api/deals/{deal}")).ShouldBeJsonAsync();
        (detail.GetProperty("stage").GetString(), detail.GetProperty("lostReason").GetString()).ShouldBe(("Lost", "Chose an in-house team"));
        var client = await (await sales.GetAsync($"/api/clients/{prospect}")).ShouldBeJsonAsync();
        client.GetProperty("status").GetString().ShouldBe("Prospect");
        sales.Dispose();
    }

    [Fact]
    public async Task A_closed_deal_cannot_be_won_or_lost_again()
    {
        var (sales, owner) = await SalesAsync();
        var prospect = await sales.CreateClientAsync("Northlight Software", owner, status: "Prospect");
        var deal = await OpenDealAsync(sales, prospect, owner, "NewClient");
        await sales.PostAsync($"/api/deals/{deal}/lose", new { reason = "No budget" });

        await (await sales.PostAsync($"/api/deals/{deal}/win", new { })).ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        await (await sales.PostAsync($"/api/deals/{deal}/lose", new { reason = "Again" })).ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        sales.Dispose();
    }

    [Fact]
    public async Task A_renewal_deal_opens_once_for_a_contract_ending_within_90_days()
    {
        var (sales, owner) = await SalesAsync();
        var client = await sales.CreateClientAsync("Copperline Telecom", owner);
        var ending = await CreateContractAsync(sales, client, Today.AddDays(60));
        await CreateContractAsync(sales, client, Today.AddDays(120));

        await RunRenewalDealsAsync();
        await RunRenewalDealsAsync();

        var deals = await (await sales.GetAsync($"/api/deals?clientId={client}")).ShouldBeJsonAsync();
        var renewal = deals.GetProperty("items").EnumerateArray().ShouldHaveSingleItem();
        renewal.GetProperty("kind").GetString().ShouldBe("Renewal");
        renewal.GetProperty("contractId").GetGuid().ShouldBe(ending);
        renewal.GetProperty("expectedCloseDate").GetString().ShouldBe(Today.AddDays(60).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        renewal.GetProperty("owner").GetProperty("id").GetGuid().ShouldBe(owner);
        sales.Dispose();
    }

    [Fact]
    public async Task Winning_a_renewal_deal_extends_its_contract_by_one_term()
    {
        var (sales, owner) = await SalesAsync();
        var client = await sales.CreateClientAsync("Seaview Hotels", owner);
        var contract = await CreateContractAsync(sales, client, Today.AddDays(30));
        await RunRenewalDealsAsync();
        var renewal = (await (await sales.GetAsync($"/api/deals?clientId={client}")).ShouldBeJsonAsync()).GetProperty("items")[0].GetProperty("id").GetGuid();

        (await sales.PostAsync($"/api/deals/{renewal}/win", new { })).StatusCode.ShouldBe(HttpStatusCode.OK);

        var detail = await (await sales.GetAsync($"/api/contracts/{contract}")).ShouldBeJsonAsync();
        detail.GetProperty("endDate").GetString().ShouldBe(Today.AddDays(31).AddMonths(12).AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        sales.Dispose();
    }

    [Fact]
    public async Task A_former_client_coming_back_is_an_expansion_and_winning_it_makes_them_active_again()
    {
        var (sales, owner) = await SalesAsync();
        var client = await sales.CreateClientAsync("Bramble & Co", owner, status: "Former");
        var deal = await OpenDealAsync(sales, client, owner, "Expansion");

        await sales.PostAsync($"/api/deals/{deal}/win", new { });

        (await (await sales.GetAsync($"/api/clients/{client}")).ShouldBeJsonAsync()).GetProperty("status").GetString().ShouldBe("Active");
        sales.Dispose();
    }

    [Fact]
    public async Task An_automatic_renewal_closes_the_open_renewal_deal_as_won()
    {
        var (sales, owner) = await SalesAsync();
        var client = await sales.CreateClientAsync("Northgate Health", owner);
        var contract = await (await sales.PostAsync("/api/contracts", new
        {
            clientId = client, startDate = Today.AddYears(-1), endDate = Today.AddDays(30), paymentTermsDays = 30, autoRenew = true, renewalTermMonths = 12,
        })).ShouldBeJsonAsync(HttpStatusCode.Created);
        await RunRenewalDealsAsync();

        await using (var scope = api.Services.CreateAsyncScope())
        {
            var later = new FakeTimeProvider(DateTimeOffset.UtcNow.AddDays(31));
            await ActivatorUtilities.CreateInstance<OutsourceCrm.Api.Features.Contracts.ContractRenewals>(scope.ServiceProvider, later)
                .RunAsync(TestContext.Current.CancellationToken);
        }

        var renewal = (await (await sales.GetAsync($"/api/deals?clientId={client}")).ShouldBeJsonAsync()).GetProperty("items").EnumerateArray().ShouldHaveSingleItem();
        renewal.GetProperty("stage").GetString().ShouldBe("Won");
        renewal.GetProperty("contractId").GetGuid().ShouldBe(contract.GetProperty("id").GetGuid());
        sales.Dispose();
    }

    private async Task RunRenewalDealsAsync()
    {
        await using var scope = api.Services.CreateAsyncScope();
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await ActivatorUtilities.CreateInstance<RenewalDeals>(scope.ServiceProvider, clock).RunAsync(TestContext.Current.CancellationToken);
    }

    private async Task<(ApiSession Sales, Guid Owner)> SalesAsync()
    {
        var company = await api.CreateCompanyAsync();
        var owner = await api.CreateInternalUserAsync(company, roles: ["Sales"]);
        return (await api.SignInAsync(company, "Sales"), owner.Id);
    }

    private static async Task<Guid> OpenDealAsync(
        ApiSession session, Guid client, Guid owner, string kind, int seats = 5, string role = "Senior Developer")
    {
        var response = await session.PostAsync("/api/deals", new
        {
            clientId = client, kind, title = "Team", ownerId = owner, seats, roleTitle = role, monthlyRate = 4200m,
            expectedCloseDate = Today.AddMonths(1),
        });
        return (await response.ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();
    }

    private static async Task<Guid> CreateContractAsync(ApiSession session, Guid client, DateOnly endDate)
    {
        var response = await session.PostAsync("/api/contracts", new
        {
            clientId = client, startDate = Today.AddYears(-1), endDate, paymentTermsDays = 30, autoRenew = false,
            rateLines = new[] { new { roleTitle = "Support Agent", billingModel = "PerSeatMonthly", rate = 1900m, effectiveFrom = Today.AddYears(-1) } },
        });
        return (await response.ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();
    }
}
