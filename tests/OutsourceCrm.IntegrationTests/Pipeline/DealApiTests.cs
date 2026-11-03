using System.Net;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Pipeline;

public sealed class DealApiTests(ApiFactory api)
{
    [Fact]
    public async Task Sales_opens_a_deal_and_sees_its_value_in_the_list()
    {
        var (sales, prospect, owner) = await ProspectWithSalesAsync();

        var created = await (await sales.PostAsync("/api/deals", NewDeal(prospect, owner, "NewClient"))).ShouldBeJsonAsync(HttpStatusCode.Created);
        var list = await (await sales.GetAsync("/api/deals")).ShouldBeJsonAsync();

        var deal = list.GetProperty("items").EnumerateArray().Single();
        deal.GetProperty("id").GetGuid().ShouldBe(created.GetProperty("id").GetGuid());
        deal.GetProperty("stage").GetString().ShouldBe("Lead");
        deal.GetProperty("monthlyValue").GetDecimal().ShouldBe(21_000m);
        deal.GetProperty("weightedValue").GetDecimal().ShouldBe(2_100m);
        deal.GetProperty("clientName").GetString().ShouldBe("Tallis Education");
        sales.Dispose();
    }

    [Fact]
    public async Task The_forecast_adds_up_open_deals_by_stage()
    {
        var (sales, prospect, owner) = await ProspectWithSalesAsync();
        var first = await CreateDealAsync(sales, NewDeal(prospect, owner, "NewClient"));
        await CreateDealAsync(sales, NewDeal(prospect, owner, "NewClient", seats: 2));

        (await sales.PostAsync($"/api/deals/{first}/stage", new { stage = "Negotiation" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var forecast = await (await sales.GetAsync("/api/deals/forecast")).ShouldBeJsonAsync();

        var stages = forecast.GetProperty("stages").EnumerateArray().ToDictionary(s => s.GetProperty("stage").GetString()!);
        stages["Lead"].GetProperty("count").GetInt32().ShouldBe(1);
        stages["Lead"].GetProperty("monthlyValue").GetDecimal().ShouldBe(8_400m);
        stages["Negotiation"].GetProperty("weightedValue").GetDecimal().ShouldBe(15_750m);
        forecast.GetProperty("weightedTotal").GetDecimal().ShouldBe(16_590m);
        sales.Dispose();
    }

    [Fact]
    public async Task A_new_client_deal_is_for_a_prospect_and_an_expansion_for_an_active_client()
    {
        var (sales, prospect, owner) = await ProspectWithSalesAsync();
        var active = await sales.CreateClientAsync($"Kestrel Retail {Guid.NewGuid():N}", owner, status: "Active");

        var expansionForProspect = await sales.PostAsync("/api/deals", NewDeal(prospect, owner, "Expansion"));
        var newClientForActive = await sales.PostAsync("/api/deals", NewDeal(active, owner, "NewClient"));

        (await expansionForProspect.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("kind", out _).ShouldBeTrue();
        (await newClientForActive.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("kind", out _).ShouldBeTrue();
        sales.Dispose();
    }

    [Fact]
    public async Task Won_and_lost_are_reached_only_through_their_own_actions()
    {
        var (sales, prospect, owner) = await ProspectWithSalesAsync();
        var deal = await CreateDealAsync(sales, NewDeal(prospect, owner, "NewClient"));

        await (await sales.PostAsync($"/api/deals/{deal}/stage", new { stage = "Won" })).ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        sales.Dispose();
    }

    [Fact]
    public async Task An_account_manager_sees_deals_only_for_clients_on_their_team_and_cannot_change_them()
    {
        var company = await api.CreateCompanyAsync();
        var priya = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var omar = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        using var sales = await api.SignInAsync(company, "Sales");
        var hers = await CreateDealAsync(sales, NewDeal(await sales.CreateClientAsync("Brightwater Logistics", priya.Id, status: "Prospect"), priya.Id, "NewClient"));
        var his = await CreateDealAsync(sales, NewDeal(await sales.CreateClientAsync("Kestrel Retail Group", omar.Id, status: "Prospect"), omar.Id, "NewClient"));
        using var session = await ApiSession.SignInAsync(api, priya.Email!);

        var list = await (await session.GetAsync("/api/deals")).ShouldBeJsonAsync();

        list.GetProperty("items").EnumerateArray().Select(d => d.GetProperty("id").GetGuid()).ShouldBe([hers]);
        await (await session.GetAsync($"/api/deals/{his}")).ShouldBeProblemAsync(HttpStatusCode.NotFound);
        await (await session.PostAsync($"/api/deals/{hers}/stage", new { stage = "Qualified" })).ShouldBeProblemAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task A_deal_can_be_edited_while_it_is_open()
    {
        var (sales, prospect, owner) = await ProspectWithSalesAsync();
        var deal = await CreateDealAsync(sales, NewDeal(prospect, owner, "NewClient"));

        (await sales.PatchAsync($"/api/deals/{deal}", new
        {
            title = "Support team, phase one", ownerId = owner, seats = 8, roleTitle = "Customer Support Agent", monthlyRate = 1850m,
            expectedCloseDate = "2026-09-30",
        })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var detail = await (await sales.GetAsync($"/api/deals/{deal}")).ShouldBeJsonAsync();
        detail.GetProperty("title").GetString().ShouldBe("Support team, phase one");
        detail.GetProperty("monthlyValue").GetDecimal().ShouldBe(14_800m);
        sales.Dispose();
    }

    private async Task<(ApiSession Sales, Guid Prospect, Guid Owner)> ProspectWithSalesAsync()
    {
        var company = await api.CreateCompanyAsync();
        var manager = await api.CreateInternalUserAsync(company, roles: ["Sales"]);
        var sales = await api.SignInAsync(company, "Sales");
        return (sales, await sales.CreateClientAsync("Tallis Education", manager.Id, status: "Prospect"), manager.Id);
    }

    private static object NewDeal(Guid client, Guid owner, string kind, int seats = 5) => new
    {
        clientId = client,
        kind,
        title = "Student services team",
        ownerId = owner,
        seats,
        roleTitle = "Senior Developer",
        monthlyRate = 4200m,
        expectedCloseDate = "2026-06-30",
    };

    private static async Task<Guid> CreateDealAsync(ApiSession session, object deal) =>
        (await (await session.PostAsync("/api/deals", deal)).ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();
}
