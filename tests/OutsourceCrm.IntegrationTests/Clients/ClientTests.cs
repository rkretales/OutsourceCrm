using System.Net;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Clients;

public sealed class ClientTests(ApiFactory api)
{
    [Fact]
    public async Task Sales_creates_a_client_and_its_account_manager_joins_the_account_team()
    {
        var company = await api.CreateCompanyAsync();
        var manager = await api.CreateInternalUserAsync(company, "Priya Natarajan", roles: ["Account Manager"]);
        using var sales = await api.SignInAsync(company, "Sales");

        var created = await (await sales.PostAsync("/api/clients", new
        {
            name = "Brightwater Logistics",
            status = "Active",
            industry = "Logistics",
            country = "AU",
            website = "https://brightwater.example",
            accountManagerId = manager.Id,
        })).ShouldBeJsonAsync(HttpStatusCode.Created);

        var detail = await (await sales.GetAsync($"/api/clients/{created.GetProperty("id").GetGuid()}")).ShouldBeJsonAsync();
        detail.GetProperty("name").GetString().ShouldBe("Brightwater Logistics");
        detail.GetProperty("accountManager").GetProperty("displayName").GetString().ShouldBe("Priya Natarajan");
        detail.GetProperty("accountTeam").EnumerateArray().Select(m => m.GetProperty("id").GetGuid()).ShouldBe([manager.Id]);
    }

    [Fact]
    public async Task The_client_list_is_paged_searchable_and_sorted_by_name()
    {
        var company = await api.CreateCompanyAsync();
        var manager = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        using var sales = await api.SignInAsync(company, "Sales");
        foreach (var name in new[] { "Northgate Health", "Acme Retail", "Northwind Freight", "Brightwater Logistics" })
        {
            await sales.CreateClientAsync(name, manager.Id);
        }

        var firstPage = await (await sales.GetAsync("/api/clients?pageSize=2")).ShouldBeJsonAsync();
        var search = await (await sales.GetAsync("/api/clients?search=north")).ShouldBeJsonAsync();

        firstPage.GetProperty("total").GetInt32().ShouldBe(4);
        firstPage.GetProperty("items").EnumerateArray().Select(c => c.GetProperty("name").GetString())
            .ShouldBe(["Acme Retail", "Brightwater Logistics"]);
        search.GetProperty("items").EnumerateArray().Select(c => c.GetProperty("name").GetString())
            .ShouldBe(["Northgate Health", "Northwind Freight"]);
    }

    [Fact]
    public async Task A_page_size_above_the_limit_is_a_validation_error()
    {
        var company = await api.CreateCompanyAsync();
        using var sales = await api.SignInAsync(company, "Sales");

        await (await sales.GetAsync("/api/clients?pageSize=500")).ShouldBeProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Client_names_are_unique_within_a_company_ignoring_case()
    {
        var company = await api.CreateCompanyAsync();
        var manager = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        using var sales = await api.SignInAsync(company, "Sales");
        await sales.CreateClientAsync("Acme Retail", manager.Id);

        var duplicate = await sales.PostAsync("/api/clients", new { name = "ACME RETAIL", status = "Prospect", accountManagerId = manager.Id });

        await duplicate.ShouldBeProblemAsync(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task The_account_manager_must_be_an_internal_user_of_the_same_company()
    {
        var company = await api.CreateCompanyAsync();
        var stranger = await api.CreateInternalUserAsync(await api.CreateCompanyAsync(), roles: ["Account Manager"]);
        using var sales = await api.SignInAsync(company, "Sales");

        var response = await sales.PostAsync("/api/clients", new { name = "Acme Retail", status = "Prospect", accountManagerId = stranger.Id });

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").TryGetProperty("accountManagerId", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Editing_a_client_changes_its_details_and_moves_the_old_account_manager_off_nothing_else()
    {
        var company = await api.CreateCompanyAsync();
        var first = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var second = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        using var sales = await api.SignInAsync(company, "Sales");
        var id = await sales.CreateClientAsync("Acme Retail", first.Id);

        (await sales.PatchAsync($"/api/clients/{id}", new { name = "Acme Retail Group", accountManagerId = second.Id }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var detail = await (await sales.GetAsync($"/api/clients/{id}")).ShouldBeJsonAsync();
        detail.GetProperty("name").GetString().ShouldBe("Acme Retail Group");
        detail.GetProperty("accountManager").GetProperty("id").GetGuid().ShouldBe(second.Id);
        // The previous account manager stays on the team until someone removes them.
        detail.GetProperty("accountTeam").EnumerateArray().Select(m => m.GetProperty("id").GetGuid()).ShouldBe([first.Id, second.Id], ignoreOrder: true);
    }

    [Fact]
    public async Task A_client_cannot_be_renamed_to_a_blank_name()
    {
        var company = await api.CreateCompanyAsync();
        var manager = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        using var sales = await api.SignInAsync(company, "Sales");
        var id = await sales.CreateClientAsync("Acme Retail", manager.Id);

        var response = await sales.PatchAsync($"/api/clients/{id}", new { name = "   " });

        (await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("name", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Creating_a_client_needs_clients_manage()
    {
        var company = await api.CreateCompanyAsync();
        var manager = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        using var recruiter = await api.SignInAsync(company, "Recruiter");

        var response = await recruiter.PostAsync("/api/clients", new { name = "Acme Retail", status = "Prospect", accountManagerId = manager.Id });

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Another_companys_client_is_not_found()
    {
        var mine = await api.CreateCompanyAsync();
        var theirs = await api.CreateCompanyAsync();
        var theirManager = await api.CreateInternalUserAsync(theirs, roles: ["Account Manager"]);
        using var theirSales = await api.SignInAsync(theirs, "Sales");
        var theirClient = await theirSales.CreateClientAsync("Their Client", theirManager.Id);
        using var mySales = await api.SignInAsync(mine, "Sales");

        await (await mySales.GetAsync($"/api/clients/{theirClient}")).ShouldBeProblemAsync(HttpStatusCode.NotFound);
        await (await mySales.PatchAsync($"/api/clients/{theirClient}", new { name = "Mine now" })).ShouldBeProblemAsync(HttpStatusCode.NotFound);
        (await (await mySales.GetAsync("/api/clients")).ShouldBeJsonAsync()).GetProperty("total").GetInt32().ShouldBe(0);
    }
}
