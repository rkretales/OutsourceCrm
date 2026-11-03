using System.Net;
using System.Text.Json;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Access;

public sealed class RoleAdminTests(ApiFactory api)
{
    [Fact]
    public async Task A_company_can_create_a_custom_role_and_grant_it()
    {
        var (company, admin) = await CompanyWithAdminAsync();
        var created = await (await admin.PostAsync("/api/roles", new
        {
            name = "Billing Clerk",
            kind = "Internal",
            dataScope = "Assigned",
            permissions = new[] { "invoices.view", "timesheets.view" },
        })).ShouldBeJsonAsync(HttpStatusCode.Created);
        var clerk = await api.CreateInternalUserAsync(company);

        (await admin.PatchAsync($"/api/users/{clerk.Id}", new { roleIds = new[] { created.GetProperty("id").GetGuid() } }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var session = await ApiSession.SignInAsync(api, clerk.Email!);
        var me = await (await session.GetAsync("/api/me")).ShouldBeJsonAsync();
        me.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()).ShouldBe(["invoices.view", "timesheets.view"]);
        me.GetProperty("dataScope").GetString().ShouldBe("Assigned");
    }

    [Fact]
    public async Task Editing_a_role_changes_what_its_holders_can_do()
    {
        var (company, admin) = await CompanyWithAdminAsync();
        var salesRole = await RoleAsync(admin, "Sales");
        var seller = await api.CreateInternalUserAsync(company, roles: ["Sales"]);

        var response = await admin.PutAsync($"/api/roles/{salesRole.GetProperty("id").GetGuid()}", new
        {
            name = "Sales",
            dataScope = "All",
            permissions = new[] { "pipeline.view" },
        });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var session = await ApiSession.SignInAsync(api, seller.Email!);
        var me = await (await session.GetAsync("/api/me")).ShouldBeJsonAsync();
        me.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()).ShouldBe(["pipeline.view"]);
    }

    [Fact]
    public async Task An_internal_role_cannot_hold_portal_permissions()
    {
        var (_, admin) = await CompanyWithAdminAsync();

        var response = await admin.PostAsync("/api/roles", new
        {
            name = "Confused", kind = "Internal", dataScope = "All", permissions = new[] { "clients.view", "portal.team.view" },
        });

        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Role_names_are_unique_within_a_company()
    {
        var (_, admin) = await CompanyWithAdminAsync();

        var response = await admin.PostAsync("/api/roles", new { name = "finance", kind = "Internal", dataScope = "All", permissions = Array.Empty<string>() });

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task The_owner_role_cannot_be_edited_or_deleted()
    {
        var (_, admin) = await CompanyWithAdminAsync();
        var ownerId = (await RoleAsync(admin, "Owner")).GetProperty("id").GetGuid();

        var edit = await admin.PutAsync($"/api/roles/{ownerId}", new { name = "Owner", dataScope = "All", permissions = new[] { "clients.view" } });
        var delete = await admin.DeleteAsync($"/api/roles/{ownerId}");

        await edit.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        await delete.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_role_can_be_deleted_only_when_nobody_holds_it()
    {
        var (company, admin) = await CompanyWithAdminAsync();
        await api.CreateInternalUserAsync(company, roles: ["Recruiter"]);
        var recruiterId = (await RoleAsync(admin, "Recruiter")).GetProperty("id").GetGuid();
        var supportId = (await RoleAsync(admin, "Support Agent")).GetProperty("id").GetGuid();

        await (await admin.DeleteAsync($"/api/roles/{recruiterId}")).ShouldBeProblemAsync(HttpStatusCode.Conflict);
        (await admin.DeleteAsync($"/api/roles/{supportId}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Another_companys_role_cannot_be_edited()
    {
        var (_, admin) = await CompanyWithAdminAsync();
        var theirs = await api.CreateCompanyAsync();
        var theirRoleId = (await api.RoleIdsAsync(theirs)).First();

        var response = await admin.PutAsync($"/api/roles/{theirRoleId}", new { name = "Mine now", dataScope = "All", permissions = Array.Empty<string>() });

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    private async Task<(OutsourceCrm.Api.Features.Access.Company Company, ApiSession Admin)> CompanyWithAdminAsync()
    {
        var company = await api.CreateCompanyAsync();
        var admin = await api.CreateInternalUserAsync(company, roles: ["Admin"]);
        return (company, await ApiSession.SignInAsync(api, admin.Email!));
    }

    private static async Task<JsonElement> RoleAsync(ApiSession session, string name)
    {
        var roles = await (await session.GetAsync("/api/roles")).ShouldBeJsonAsync();
        return roles.EnumerateArray().Single(r => r.GetProperty("name").GetString() == name);
    }
}
