using System.Net;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Access;

public sealed class PermissionTests(ApiFactory api)
{
    [Fact]
    public async Task Me_lists_the_union_of_the_users_role_permissions_and_their_widest_data_scope()
    {
        var company = await api.CreateCompanyAsync();
        var user = await api.CreateInternalUserAsync(company, roles: ["Support Agent", "Recruiter"]);
        using var session = await ApiSession.SignInAsync(api, user.Email!);

        var me = await (await session.GetAsync("/api/me")).ShouldBeJsonAsync();

        me.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()).ShouldBe(
            ["clients.view", "recruitment.manage", "recruitment.view", "requests.manage", "requests.view", "staff.view"],
            ignoreOrder: true);
        me.GetProperty("dataScope").GetString().ShouldBe("All");
    }

    [Fact]
    public async Task A_user_without_the_permission_is_forbidden()
    {
        var company = await api.CreateCompanyAsync();
        var user = await api.CreateInternalUserAsync(company, roles: ["Sales"]);
        using var session = await ApiSession.SignInAsync(api, user.Email!);

        await (await session.GetAsync("/api/roles")).ShouldBeProblemAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task The_permission_catalogue_describes_every_permission()
    {
        var company = await api.CreateCompanyAsync();
        var admin = await api.CreateInternalUserAsync(company, roles: ["Admin"]);
        using var session = await ApiSession.SignInAsync(api, admin.Email!);

        var catalogue = await (await session.GetAsync("/api/permissions")).ShouldBeJsonAsync();

        var invoicesIssue = catalogue.EnumerateArray().Single(p => p.GetProperty("name").GetString() == "invoices.issue");
        invoicesIssue.GetProperty("area").GetString().ShouldBe("Invoices");
        invoicesIssue.GetProperty("kind").GetString().ShouldBe("Internal");
        invoicesIssue.GetProperty("description").GetString().ShouldNotBeNullOrWhiteSpace();
    }
}
