using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Access;

public sealed class UserAdminTests(ApiFactory api)
{
    [Fact]
    public async Task An_invited_user_accepts_with_a_password_and_signs_in_with_the_invited_roles()
    {
        var (company, admin) = await CompanyWithAdminAsync();
        var recruiterRole = await RoleIdAsync(admin, "Recruiter");
        var email = $"{Guid.NewGuid():N}@example.test";

        var invited = await (await admin.PostAsync("/api/users", new { email, displayName = "Ivy Chen", roleIds = new[] { recruiterRole } }))
            .ShouldBeJsonAsync(HttpStatusCode.Created);
        var token = TokenFrom(invited);
        var listed = await ListedUserAsync(admin, email);
        listed.GetProperty("status").GetString().ShouldBe("Invited");

        using var anonymous = await ApiSession.StartAsync(api);
        (await anonymous.PostAsync($"/api/invitations/{token}/accept", new { password = "A-long-enough-pw" })).StatusCode
            .ShouldBe(HttpStatusCode.NoContent);

        using var ivy = await ApiSession.SignInAsync(api, email, "A-long-enough-pw");
        var me = await (await ivy.GetAsync("/api/me")).ShouldBeJsonAsync();
        me.GetProperty("company").GetProperty("id").GetGuid().ShouldBe(company.Id);
        me.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()).ShouldContain("recruitment.manage");
        (await ListedUserAsync(admin, email)).GetProperty("status").GetString().ShouldBe("Active");
    }

    [Fact]
    public async Task An_invitation_works_only_once()
    {
        var (_, admin) = await CompanyWithAdminAsync();
        var token = TokenFrom(await (await admin.PostAsync("/api/users", NewInvite())).ShouldBeJsonAsync(HttpStatusCode.Created));
        using var anonymous = await ApiSession.StartAsync(api);
        await anonymous.PostAsync($"/api/invitations/{token}/accept", new { password = "A-long-enough-pw" });

        var second = await anonymous.PostAsync($"/api/invitations/{token}/accept", new { password = "Another-long-pw" });

        await second.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task An_invitation_expires_after_seven_days()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var timed = api.WithWebHostBuilder(b => b.ConfigureServices(s => s.AddSingleton<TimeProvider>(clock)));
        var company = await timed.CreateCompanyAsync();
        var adminUser = await timed.CreateInternalUserAsync(company, roles: ["Admin"]);
        using var admin = await ApiSession.SignInAsync(timed, adminUser.Email!);
        var token = TokenFrom(await (await admin.PostAsync("/api/users", NewInvite())).ShouldBeJsonAsync(HttpStatusCode.Created));

        clock.Advance(TimeSpan.FromDays(7) + TimeSpan.FromMinutes(1));
        using var anonymous = await ApiSession.StartAsync(timed);
        var response = await anonymous.PostAsync($"/api/invitations/{token}/accept", new { password = "A-long-enough-pw" });

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task An_email_that_already_has_an_account_cannot_be_invited()
    {
        var (company, admin) = await CompanyWithAdminAsync();
        var existing = await api.CreateInternalUserAsync(company);

        var response = await admin.PostAsync("/api/users", NewInvite(existing.Email));

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Changing_a_users_roles_applies_on_their_next_request()
    {
        var (company, admin) = await CompanyWithAdminAsync();
        var target = await api.CreateInternalUserAsync(company, roles: ["Sales"]);
        using var targetSession = await ApiSession.SignInAsync(api, target.Email!);
        var recruiter = await RoleIdAsync(admin, "Recruiter");

        (await admin.PatchAsync($"/api/users/{target.Id}", new { roleIds = new[] { recruiter } })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var me = await (await targetSession.GetAsync("/api/me")).ShouldBeJsonAsync();
        var permissions = me.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()).ToList();
        permissions.ShouldContain("recruitment.manage");
        permissions.ShouldNotContain("pipeline.manage");
    }

    [Fact]
    public async Task Deactivating_a_user_ends_their_open_session()
    {
        var (company, admin) = await CompanyWithAdminAsync();
        var target = await api.CreateInternalUserAsync(company, roles: ["Sales"]);
        using var targetSession = await ApiSession.SignInAsync(api, target.Email!);

        (await admin.PatchAsync($"/api/users/{target.Id}", new { isActive = false })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await (await targetSession.GetAsync("/api/me")).ShouldBeProblemAsync(HttpStatusCode.Unauthorized);
        (await ListedUserAsync(admin, target.Email!)).GetProperty("status").GetString().ShouldBe("Deactivated");
    }

    [Fact]
    public async Task The_last_owner_cannot_lose_the_owner_role()
    {
        var company = await api.CreateCompanyAsync();
        var owner = await api.CreateInternalUserAsync(company, roles: ["Owner"]);
        using var session = await ApiSession.SignInAsync(api, owner.Email!);
        var admin = await RoleIdAsync(session, "Admin");

        var response = await session.PatchAsync($"/api/users/{owner.Id}", new { roleIds = new[] { admin } });

        (await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString()!.ShouldContain("Owner");
    }

    [Fact]
    public async Task Only_an_owner_can_grant_the_owner_role()
    {
        var (company, admin) = await CompanyWithAdminAsync();
        var target = await api.CreateInternalUserAsync(company, roles: ["Sales"]);
        var owner = await RoleIdAsync(admin, "Owner");

        var response = await admin.PatchAsync($"/api/users/{target.Id}", new { roleIds = new[] { owner } });

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Another_companys_user_cannot_be_changed()
    {
        var (_, admin) = await CompanyWithAdminAsync();
        var otherCompany = await api.CreateCompanyAsync();
        var stranger = await api.CreateInternalUserAsync(otherCompany, roles: ["Sales"]);

        var response = await admin.PatchAsync($"/api/users/{stranger.Id}", new { isActive = false });

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Users_without_admin_users_cannot_see_the_user_list()
    {
        var company = await api.CreateCompanyAsync();
        var finance = await api.CreateInternalUserAsync(company, roles: ["Finance"]);
        using var session = await ApiSession.SignInAsync(api, finance.Email!);

        await (await session.GetAsync("/api/users")).ShouldBeProblemAsync(HttpStatusCode.Forbidden);
    }

    private async Task<(OutsourceCrm.Api.Features.Access.Company Company, ApiSession Admin)> CompanyWithAdminAsync()
    {
        var company = await api.CreateCompanyAsync();
        var admin = await api.CreateInternalUserAsync(company, roles: ["Admin"]);
        return (company, await ApiSession.SignInAsync(api, admin.Email!));
    }

    private static object NewInvite(string? email = null) =>
        new { email = email ?? $"{Guid.NewGuid():N}@example.test", displayName = "New Person", roleIds = Array.Empty<Guid>() };

    private static string TokenFrom(JsonElement invited) =>
        invited.GetProperty("invitationLink").GetString()!.Split("/accept-invitation/")[1];

    private static async Task<Guid> RoleIdAsync(ApiSession session, string name)
    {
        var roles = await (await session.GetAsync("/api/roles")).ShouldBeJsonAsync();
        return roles.EnumerateArray().Single(r => r.GetProperty("name").GetString() == name).GetProperty("id").GetGuid();
    }

    private static async Task<JsonElement> ListedUserAsync(ApiSession session, string email)
    {
        var users = await (await session.GetAsync("/api/users")).ShouldBeJsonAsync();
        return users.EnumerateArray().Single(u => u.GetProperty("email").GetString() == email);
    }
}
