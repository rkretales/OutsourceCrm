using System.Net;
using System.Text.Json;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Contracts;

public sealed class ContractApiTests(ApiFactory api)
{
    [Fact]
    public async Task Sales_creates_a_contract_with_a_rate_card_and_sees_it_on_the_client()
    {
        var (sales, client, _) = await ClientWithSalesAsync();

        var created = await (await sales.PostAsync("/api/contracts", NewContract(client))).ShouldBeJsonAsync(HttpStatusCode.Created);
        var contract = await (await sales.GetAsync($"/api/contracts/{created.GetProperty("id").GetGuid()}")).ShouldBeJsonAsync();

        contract.GetProperty("reference").GetString().ShouldBe("MSA-2026-001");
        contract.GetProperty("status").GetString().ShouldBe("Active");
        contract.GetProperty("rateLines").EnumerateArray().Select(l => (l.GetProperty("roleTitle").GetString(), l.GetProperty("rate").GetDecimal()))
            .ShouldBe([("QA Analyst", 18.5m), ("Senior Developer", 4200m)]);
        var forClient = await (await sales.GetAsync($"/api/contracts?clientId={client}")).ShouldBeJsonAsync();
        forClient.GetProperty("items").GetArrayLength().ShouldBe(1);
        sales.Dispose();
    }

    [Fact]
    public async Task Overlapping_rates_for_one_role_are_refused_with_the_field_at_fault()
    {
        var (sales, client, _) = await ClientWithSalesAsync();
        var contract = await CreateContractAsync(sales, client);

        var response = await sales.PostAsync($"/api/contracts/{contract}/rate-lines", new
        {
            roleTitle = "Senior Developer", billingModel = "PerSeatMonthly", rate = 4500m, effectiveFrom = "2026-06-01",
        });

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").TryGetProperty("effectiveFrom", out _).ShouldBeTrue();
        sales.Dispose();
    }

    [Fact]
    public async Task A_rate_change_ends_the_old_rate_and_adds_the_new_one()
    {
        var (sales, client, _) = await ClientWithSalesAsync();
        var contract = await CreateContractAsync(sales, client);
        var oldLine = (await RateLinesAsync(sales, contract)).Single(l => l.GetProperty("roleTitle").GetString() == "Senior Developer");

        (await sales.PatchAsync($"/api/rate-lines/{oldLine.GetProperty("id").GetGuid()}", new { effectiveTo = "2026-06-30" }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await sales.PostAsync($"/api/contracts/{contract}/rate-lines", new
        {
            roleTitle = "Senior Developer", billingModel = "PerSeatMonthly", rate = 4500m, effectiveFrom = "2026-07-01",
        })).StatusCode.ShouldBe(HttpStatusCode.Created);

        var lines = (await RateLinesAsync(sales, contract)).Where(l => l.GetProperty("roleTitle").GetString() == "Senior Developer").ToList();
        lines.Select(l => l.GetProperty("rate").GetDecimal()).ShouldBe([4200m, 4500m]);
        sales.Dispose();
    }

    [Fact]
    public async Task Two_rates_for_one_role_sent_at_once_are_never_both_saved()
    {
        var (sales, client, _) = await ClientWithSalesAsync();
        var contract = await CreateContractAsync(sales, client);
        var rate = new { roleTitle = "Data Analyst", billingModel = "Hourly", rate = 22m, effectiveFrom = "2026-03-01" };

        var responses = await Task.WhenAll(
            sales.PostAsync($"/api/contracts/{contract}/rate-lines", rate),
            sales.PostAsync($"/api/contracts/{contract}/rate-lines", rate));

        responses.Count(r => r.StatusCode == HttpStatusCode.Created).ShouldBe(1);
        (await RateLinesAsync(sales, contract)).Count(l => l.GetProperty("roleTitle").GetString() == "Data Analyst").ShouldBe(1);
        sales.Dispose();
    }

    [Fact]
    public async Task A_rate_on_a_new_contract_that_breaks_a_rule_is_reported_against_its_line()
    {
        var (sales, client, _) = await ClientWithSalesAsync();

        var response = await sales.PostAsync("/api/contracts", new
        {
            clientId = client, startDate = "2026-01-01", paymentTermsDays = 30, autoRenew = false,
            rateLines = new[] { new { roleTitle = "QA Analyst", billingModel = "Hourly", rate = 18.5m, effectiveFrom = "2025-12-01" } },
        });

        (await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("rateLines[0].effectiveFrom", out _).ShouldBeTrue();
        sales.Dispose();
    }

    [Fact]
    public async Task The_rate_card_of_an_ended_contract_cannot_change()
    {
        var (sales, client, _) = await ClientWithSalesAsync();
        var created = await sales.PostAsync("/api/contracts", new { clientId = client, startDate = "2024-01-01", endDate = "2024-12-31", paymentTermsDays = 30, autoRenew = false });
        var contract = (await created.ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();

        var response = await sales.PostAsync($"/api/contracts/{contract}/rate-lines", new
        {
            roleTitle = "QA Analyst", billingModel = "Hourly", rate = 18.5m, effectiveFrom = "2024-06-01",
        });

        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        sales.Dispose();
    }

    [Fact]
    public async Task Contracts_of_clients_outside_the_data_scope_are_not_found()
    {
        var company = await api.CreateCompanyAsync();
        var priya = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var omar = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        using var sales = await api.SignInAsync(company, "Sales");
        var hers = await CreateContractAsync(sales, await sales.CreateClientAsync("Brightwater Logistics", priya.Id));
        var his = await CreateContractAsync(sales, await sales.CreateClientAsync("Kestrel Retail Group", omar.Id));
        using var session = await ApiSession.SignInAsync(api, priya.Email!);

        var list = await (await session.GetAsync("/api/contracts")).ShouldBeJsonAsync();

        list.GetProperty("items").EnumerateArray().Select(c => c.GetProperty("id").GetGuid()).ShouldBe([hers]);
        await (await session.GetAsync($"/api/contracts/{his}")).ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_contract_cannot_be_made_for_a_client_the_user_cannot_see()
    {
        var (sales, _, _) = await ClientWithSalesAsync();
        var (otherSales, otherClient, _) = await ClientWithSalesAsync();

        var response = await sales.PostAsync("/api/contracts", NewContract(otherClient));

        (await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("clientId", out _).ShouldBeTrue();
        sales.Dispose();
        otherSales.Dispose();
    }

    [Fact]
    public async Task People_without_contracts_view_cannot_see_contracts()
    {
        var company = await api.CreateCompanyAsync();
        using var recruiter = await api.SignInAsync(company, "Recruiter");

        await (await recruiter.GetAsync("/api/contracts")).ShouldBeProblemAsync(HttpStatusCode.Forbidden);
    }

    private async Task<(ApiSession Sales, Guid Client, Guid Manager)> ClientWithSalesAsync()
    {
        var company = await api.CreateCompanyAsync();
        var manager = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var sales = await api.SignInAsync(company, "Sales");
        return (sales, await sales.CreateClientAsync("Brightwater Logistics", manager.Id), manager.Id);
    }

    private static object NewContract(Guid client) => new
    {
        clientId = client,
        reference = "MSA-2026-001",
        startDate = "2026-01-01",
        endDate = "2027-12-31",
        paymentTermsDays = 30,
        autoRenew = true,
        renewalTermMonths = 12,
        rateLines = new object[]
        {
            new { roleTitle = "Senior Developer", billingModel = "PerSeatMonthly", rate = 4200m, effectiveFrom = "2026-01-01" },
            new { roleTitle = "QA Analyst", billingModel = "Hourly", rate = 18.5m, effectiveFrom = "2026-01-01" },
        },
    };

    private static async Task<Guid> CreateContractAsync(ApiSession session, Guid client) =>
        (await (await session.PostAsync("/api/contracts", NewContract(client))).ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();

    private static async Task<List<JsonElement>> RateLinesAsync(ApiSession session, Guid contract) =>
        [.. (await (await session.GetAsync($"/api/contracts/{contract}")).ShouldBeJsonAsync()).GetProperty("rateLines").EnumerateArray()];
}
