using System.Net;
using System.Text.Json;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Access;

/// <summary>Rules that stop administrators widening their own access or locking the company out.</summary>
public sealed class AccessGuardTests(ApiFactory api)
{
    [Fact]
    public async Task An_admin_cannot_create_a_role_with_a_permission_they_do_not_hold()
    {
        var (_, admin) = await CompanyWithAdminAsync();

        var response = await admin.PostAsync("/api/roles", new
        {
            name = "Self-service billing", kind = "Internal", dataScope = "All", permissions = new[] { "invoices.view", "invoices.issue" },
        });

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden);
        problem.GetProperty("detail").GetString()!.ShouldContain("invoices.issue");
    }

    [Fact]
    public async Task An_admin_cannot_add_a_permission_they_do_not_hold_to_an_existing_role()
    {
        var (_, admin) = await CompanyWithAdminAsync();
        var sales = await RoleAsync(admin, "Sales");

        var response = await admin.PutAsync($"/api/roles/{sales.GetProperty("id").GetGuid()}", new
        {
            name = "Sales", dataScope = "All", permissions = new[] { "pipeline.view", "invoices.issue" },
        });

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task An_admin_cannot_give_anyone_a_role_with_permissions_they_do_not_hold()
    {
        var (company, admin) = await CompanyWithAdminAsync();
        var target = await api.CreateInternalUserAsync(company, roles: ["Sales"]);
        var finance = (await RoleAsync(admin, "Finance")).GetProperty("id").GetGuid();

        var response = await admin.PatchAsync($"/api/users/{target.Id}", new { roleIds = new[] { finance } });

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task An_admin_can_still_edit_a_user_who_keeps_a_role_the_admin_could_not_grant()
    {
        var (company, admin) = await CompanyWithAdminAsync();
        var target = await api.CreateInternalUserAsync(company, roles: ["Finance"]);
        var finance = (await RoleAsync(admin, "Finance")).GetProperty("id").GetGuid();
        var sales = (await RoleAsync(admin, "Sales")).GetProperty("id").GetGuid();

        var response = await admin.PatchAsync($"/api/users/{target.Id}", new { roleIds = new[] { finance, sales } });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Only_an_owner_can_deactivate_an_owner()
    {
        var company = await api.CreateCompanyAsync();
        var owner = await api.CreateInternalUserAsync(company, roles: ["Owner"]);
        await api.CreateInternalUserAsync(company, roles: ["Owner"]);
        var (_, admin) = (company, await ApiSession.SignInAsync(api, (await api.CreateInternalUserAsync(company, roles: ["Admin"])).Email!));

        var response = await admin.PatchAsync($"/api/users/{owner.Id}", new { isActive = false });

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Leaving_out_the_roles_of_an_invitation_is_a_validation_error()
    {
        var (_, admin) = await CompanyWithAdminAsync();

        var response = await admin.PostAsync("/api/users", new { email = $"{Guid.NewGuid():N}@example.test", displayName = "No Roles" });

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").EnumerateObject().Select(e => e.Name).ShouldContain(n => n.Equals("RoleIds", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task A_pending_invitation_can_be_reissued_and_the_old_link_stops_working()
    {
        var (_, admin) = await CompanyWithAdminAsync();
        var invited = await (await admin.PostAsync("/api/users", new
        {
            email = $"{Guid.NewGuid():N}@example.test", displayName = "Late Starter", roleIds = Array.Empty<Guid>(),
        })).ShouldBeJsonAsync(HttpStatusCode.Created);
        var oldToken = TokenFrom(invited);

        var reissued = await (await admin.PostAsync($"/api/users/{invited.GetProperty("id").GetGuid()}/invitation")).ShouldBeJsonAsync();

        using var anonymous = await ApiSession.StartAsync(api);
        await (await anonymous.PostAsync($"/api/invitations/{oldToken}/accept", new { password = "A-long-enough-pw" }))
            .ShouldBeProblemAsync(HttpStatusCode.NotFound);
        (await anonymous.PostAsync($"/api/invitations/{TokenFrom(reissued)}/accept", new { password = "A-long-enough-pw" }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private async Task<(OutsourceCrm.Api.Features.Access.Company Company, ApiSession Admin)> CompanyWithAdminAsync()
    {
        var company = await api.CreateCompanyAsync();
        var admin = await api.CreateInternalUserAsync(company, roles: ["Admin"]);
        return (company, await ApiSession.SignInAsync(api, admin.Email!));
    }

    private static string TokenFrom(JsonElement invited) =>
        invited.GetProperty("invitationLink").GetString()!.Split("/accept-invitation/")[1];

    private static async Task<JsonElement> RoleAsync(ApiSession session, string name)
    {
        var roles = await (await session.GetAsync("/api/roles")).ShouldBeJsonAsync();
        return roles.EnumerateArray().Single(r => r.GetProperty("name").GetString() == name);
    }
}
