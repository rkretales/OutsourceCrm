using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Clients;

public sealed class TeamOptionsTests(ApiFactory api)
{
    [Fact]
    public async Task People_who_manage_clients_can_list_the_active_internal_users_to_put_on_a_team()
    {
        var company = await api.CreateCompanyAsync();
        var priya = await api.CreateInternalUserAsync(company, "Priya Natarajan", roles: ["Account Manager"]);
        var gone = await api.CreateInternalUserAsync(company, "Former Colleague", roles: ["Account Manager"]);
        await api.DeactivateAsync(gone);
        await api.CreateInternalUserAsync(await api.CreateCompanyAsync(), "Someone Elsewhere");
        using var sales = await api.SignInAsync(company, "Sales");

        var options = await (await sales.GetAsync("/api/clients/team-options")).ShouldBeJsonAsync();

        var names = options.EnumerateArray().Select(p => p.GetProperty("displayName").GetString()).ToList();
        names.ShouldContain("Priya Natarajan");
        names.ShouldNotContain("Former Colleague");
        names.ShouldNotContain("Someone Elsewhere");
    }
}
