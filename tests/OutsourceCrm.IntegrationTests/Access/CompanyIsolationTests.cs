using System.Net;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Access;

/// <summary>ADR 0001: one company never sees or touches another company's records.</summary>
public sealed class CompanyIsolationTests(ApiFactory api)
{
    [Fact]
    public async Task A_company_lists_only_its_own_roles()
    {
        var mine = await api.CreateCompanyAsync();
        var theirs = await api.CreateCompanyAsync();
        var admin = await api.CreateInternalUserAsync(mine, roles: ["Admin"]);
        var theirRoleIds = await api.RoleIdsAsync(theirs);
        using var session = await ApiSession.SignInAsync(api, admin.Email!);

        var roles = await (await session.GetAsync("/api/roles")).ShouldBeJsonAsync();

        var ids = roles.EnumerateArray().Select(r => r.GetProperty("id").GetGuid()).ToList();
        ids.Count.ShouldBe(10);
        ids.ShouldNotContain(id => theirRoleIds.Contains(id));
    }

    [Fact]
    public async Task Another_companys_role_is_not_found()
    {
        var mine = await api.CreateCompanyAsync();
        var theirs = await api.CreateCompanyAsync();
        var admin = await api.CreateInternalUserAsync(mine, roles: ["Admin"]);
        var theirRoleId = (await api.RoleIdsAsync(theirs)).First();
        using var session = await ApiSession.SignInAsync(api, admin.Email!);

        await (await session.GetAsync($"/api/roles/{theirRoleId}")).ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }
}
