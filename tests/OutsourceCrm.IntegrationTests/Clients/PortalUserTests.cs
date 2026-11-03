using System.Net;
using System.Text.Json;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Clients;

public sealed class PortalUserTests(ApiFactory api)
{
    [Fact]
    public async Task An_invited_portal_user_signs_in_to_their_own_client_with_portal_permissions()
    {
        var (sales, client) = await ClientWithSalesAsync("Brightwater Logistics");
        var email = NewEmail();

        var invited = await (await sales.PostAsync($"/api/clients/{client}/portal-users", new
        {
            email, displayName = "Rosa Field", roleIds = new[] { await PortalRoleAsync(sales, "Client Manager") },
        })).ShouldBeJsonAsync(HttpStatusCode.Created);
        using var rosa = await AcceptAndSignInAsync(invited, email);

        var me = await (await rosa.GetAsync("/api/me")).ShouldBeJsonAsync();
        me.GetProperty("kind").GetString().ShouldBe("Portal");
        me.GetProperty("client").GetProperty("name").GetString().ShouldBe("Brightwater Logistics");
        me.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()).ShouldAllBe(p => p!.StartsWith("portal."));
        var listed = await (await sales.GetAsync($"/api/clients/{client}/portal-users")).ShouldBeJsonAsync();
        listed.EnumerateArray().Single().GetProperty("email").GetString().ShouldBe(email);
        sales.Dispose();
    }

    [Fact]
    public async Task A_portal_user_cannot_use_the_internal_api()
    {
        var (sales, client) = await ClientWithSalesAsync("Brightwater Logistics");
        using var rosa = await InvitePortalUserAsync(sales, client, "Client Admin");

        await (await rosa.GetAsync("/api/clients")).ShouldBeProblemAsync(HttpStatusCode.Forbidden);
        await (await rosa.GetAsync($"/api/clients/{client}")).ShouldBeProblemAsync(HttpStatusCode.Forbidden);
        sales.Dispose();
    }

    [Fact]
    public async Task An_internal_role_cannot_be_given_to_a_portal_user()
    {
        var company = await api.CreateCompanyAsync();
        var manager = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        using var admin = await api.SignInAsync(company, "Admin");
        var client = await admin.CreateClientAsync("Brightwater Logistics", manager.Id);
        var sales = await InternalRoleAsync(admin, "Sales");

        var response = await admin.PostAsync($"/api/clients/{client}/portal-users", new
        {
            email = NewEmail(), displayName = "Wrong Kind", roleIds = new[] { sales },
        });

        (await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("roleIds", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task A_client_admin_invites_colleagues_to_their_own_client_only()
    {
        var (sales, client) = await ClientWithSalesAsync("Brightwater Logistics");
        using var clientAdmin = await InvitePortalUserAsync(sales, client, "Client Admin");
        var options = await (await clientAdmin.GetAsync("/api/portal/roles")).ShouldBeJsonAsync();
        var finance = options.EnumerateArray().Single(r => r.GetProperty("name").GetString() == "Client Finance").GetProperty("id").GetGuid();
        var email = NewEmail();

        var invited = await (await clientAdmin.PostAsync("/api/portal/users", new { email, displayName = "Mei Chen", roleIds = new[] { finance } }))
            .ShouldBeJsonAsync(HttpStatusCode.Created);
        using var mei = await AcceptAndSignInAsync(invited, email);

        var me = await (await mei.GetAsync("/api/me")).ShouldBeJsonAsync();
        me.GetProperty("client").GetProperty("id").GetGuid().ShouldBe(client);
        var colleagues = await (await clientAdmin.GetAsync("/api/portal/users")).ShouldBeJsonAsync();
        colleagues.EnumerateArray().Select(u => u.GetProperty("email").GetString()).ShouldContain(email);
        sales.Dispose();
    }

    [Fact]
    public async Task Portal_users_only_see_colleagues_at_their_own_client()
    {
        var company = await api.CreateCompanyAsync();
        var manager = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var sales = await api.SignInAsync(company, "Sales");
        var brightwater = await sales.CreateClientAsync("Brightwater Logistics", manager.Id);
        var acme = await sales.CreateClientAsync("Acme Retail", manager.Id);
        using var rosa = await InvitePortalUserAsync(sales, brightwater, "Client Admin");
        using var other = await InvitePortalUserAsync(sales, acme, "Client Admin");

        var colleagues = await (await rosa.GetAsync("/api/portal/users")).ShouldBeJsonAsync();

        colleagues.GetArrayLength().ShouldBe(1);
        sales.Dispose();
    }

    [Fact]
    public async Task Inviting_colleagues_needs_portal_users_manage()
    {
        var (sales, client) = await ClientWithSalesAsync("Brightwater Logistics");
        using var manager = await InvitePortalUserAsync(sales, client, "Client Manager");

        await (await manager.GetAsync("/api/portal/users")).ShouldBeProblemAsync(HttpStatusCode.Forbidden);
        sales.Dispose();
    }

    [Fact]
    public async Task Portal_users_of_a_client_outside_the_users_data_scope_are_not_found()
    {
        var company = await api.CreateCompanyAsync();
        var priya = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var omar = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        using var sales = await api.SignInAsync(company, "Sales");
        var omarsClient = await sales.CreateClientAsync("Acme Retail", omar.Id);
        using var session = await ApiSession.SignInAsync(api, priya.Email!);

        await (await session.GetAsync($"/api/clients/{omarsClient}/portal-users")).ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    private async Task<(ApiSession Sales, Guid Client)> ClientWithSalesAsync(string name)
    {
        var company = await api.CreateCompanyAsync();
        var manager = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var sales = await api.SignInAsync(company, "Sales");
        return (sales, await sales.CreateClientAsync(name, manager.Id));
    }

    private async Task<ApiSession> InvitePortalUserAsync(ApiSession inviter, Guid client, string role)
    {
        var email = NewEmail();
        var invited = await (await inviter.PostAsync($"/api/clients/{client}/portal-users", new
        {
            email, displayName = $"{role} Person", roleIds = new[] { await PortalRoleAsync(inviter, role) },
        })).ShouldBeJsonAsync(HttpStatusCode.Created);
        return await AcceptAndSignInAsync(invited, email);
    }

    private async Task<ApiSession> AcceptAndSignInAsync(JsonElement invited, string email)
    {
        var token = invited.GetProperty("invitationLink").GetString()!.Split("/accept-invitation/")[1];
        using var anonymous = await ApiSession.StartAsync(api);
        (await anonymous.PostAsync($"/api/invitations/{token}/accept", new { password = "A-long-enough-pw" })).StatusCode
            .ShouldBe(HttpStatusCode.NoContent);
        return await ApiSession.SignInAsync(api, email, "A-long-enough-pw");
    }

    /// <summary>People who manage clients pick portal roles from this list; it needs only clients.manage.</summary>
    private static async Task<Guid> PortalRoleAsync(ApiSession session, string name)
    {
        var roles = await (await session.GetAsync("/api/clients/portal-roles")).ShouldBeJsonAsync();
        return roles.EnumerateArray().Single(r => r.GetProperty("name").GetString() == name).GetProperty("id").GetGuid();
    }

    private static async Task<Guid> InternalRoleAsync(ApiSession session, string name)
    {
        var roles = await (await session.GetAsync("/api/roles")).ShouldBeJsonAsync();
        return roles.EnumerateArray().Single(r => r.GetProperty("name").GetString() == name).GetProperty("id").GetGuid();
    }

    private static string NewEmail() => $"{Guid.NewGuid():N}@client.example";
}
