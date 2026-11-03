using System.Net;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Clients;

/// <summary>ADR 0002: a role with the Assigned data scope reaches only clients whose account team includes the user.</summary>
public sealed class DataScopeTests(ApiFactory api)
{
    [Fact]
    public async Task An_account_manager_sees_only_the_clients_on_their_team()
    {
        var company = await api.CreateCompanyAsync();
        var priya = await api.CreateInternalUserAsync(company, "Priya", roles: ["Account Manager"]);
        var omar = await api.CreateInternalUserAsync(company, "Omar", roles: ["Account Manager"]);
        using var sales = await api.SignInAsync(company, "Sales");
        var hers = await sales.CreateClientAsync("Brightwater Logistics", priya.Id);
        var his = await sales.CreateClientAsync("Acme Retail", omar.Id);
        using var session = await ApiSession.SignInAsync(api, priya.Email!);

        var list = await (await session.GetAsync("/api/clients")).ShouldBeJsonAsync();

        list.GetProperty("items").EnumerateArray().Select(c => c.GetProperty("id").GetGuid()).ShouldBe([hers]);
        list.GetProperty("total").GetInt32().ShouldBe(1);
        await (await session.GetAsync($"/api/clients/{his}")).ShouldBeProblemAsync(HttpStatusCode.NotFound);
        await (await session.PatchAsync($"/api/clients/{his}", new { industry = "Retail" })).ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Joining_an_account_team_makes_the_client_visible()
    {
        var company = await api.CreateCompanyAsync();
        var priya = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var support = await api.CreateInternalUserAsync(company, roles: ["Support Agent"]);
        using var sales = await api.SignInAsync(company, "Sales");
        var client = await sales.CreateClientAsync("Brightwater Logistics", priya.Id);
        using var supportSession = await ApiSession.SignInAsync(api, support.Email!);
        await (await supportSession.GetAsync($"/api/clients/{client}")).ShouldBeProblemAsync(HttpStatusCode.NotFound);

        (await sales.PutAsync($"/api/clients/{client}/account-team", new { userIds = new[] { support.Id } }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await (await supportSession.GetAsync($"/api/clients/{client}")).ShouldBeJsonAsync();
    }

    [Fact]
    public async Task The_account_manager_stays_on_the_team_even_when_left_out()
    {
        var company = await api.CreateCompanyAsync();
        var priya = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var support = await api.CreateInternalUserAsync(company, roles: ["Support Agent"]);
        using var sales = await api.SignInAsync(company, "Sales");
        var client = await sales.CreateClientAsync("Brightwater Logistics", priya.Id);

        await sales.PutAsync($"/api/clients/{client}/account-team", new { userIds = new[] { support.Id } });

        var detail = await (await sales.GetAsync($"/api/clients/{client}")).ShouldBeJsonAsync();
        detail.GetProperty("accountTeam").EnumerateArray().Select(m => m.GetProperty("id").GetGuid())
            .ShouldBe([priya.Id, support.Id], ignoreOrder: true);
    }

    [Fact]
    public async Task Only_active_internal_users_of_the_company_can_join_a_team()
    {
        var company = await api.CreateCompanyAsync();
        var priya = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var outsider = await api.CreateInternalUserAsync(await api.CreateCompanyAsync());
        using var sales = await api.SignInAsync(company, "Sales");
        var client = await sales.CreateClientAsync("Brightwater Logistics", priya.Id);

        var response = await sales.PutAsync($"/api/clients/{client}/account-team", new { userIds = new[] { outsider.Id } });

        (await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("userIds", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task An_account_manager_who_creates_a_client_for_someone_else_keeps_seeing_it()
    {
        var company = await api.CreateCompanyAsync();
        var priya = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var omar = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        using var session = await ApiSession.SignInAsync(api, priya.Email!);

        var client = await session.CreateClientAsync("Halden Insurance", omar.Id);

        var detail = await (await session.GetAsync($"/api/clients/{client}")).ShouldBeJsonAsync();
        detail.GetProperty("accountManager").GetProperty("id").GetGuid().ShouldBe(omar.Id);
    }

    [Fact]
    public async Task Client_names_stay_unique_even_across_clients_the_user_cannot_see()
    {
        var company = await api.CreateCompanyAsync();
        var priya = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var omar = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        using var sales = await api.SignInAsync(company, "Sales");
        await sales.CreateClientAsync("Acme Retail", omar.Id);
        using var session = await ApiSession.SignInAsync(api, priya.Email!);

        var response = await session.PostAsync("/api/clients", new { name = "Acme Retail", status = "Prospect", accountManagerId = priya.Id });

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict);
    }
}
