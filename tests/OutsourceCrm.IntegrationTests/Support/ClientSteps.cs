using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using OutsourceCrm.Api.Features.Access;

namespace OutsourceCrm.IntegrationTests.Support;

/// <summary>Arranging through the public API, for state that the API itself creates.</summary>
public static class ClientSteps
{
    /// <summary>Creates a user holding <paramref name="role"/> and signs them in.</summary>
    public static async Task<ApiSession> SignInAsync(this WebApplicationFactory<Program> api, Company company, string role)
    {
        var user = await api.CreateInternalUserAsync(company, $"{role} User", roles: [role]);
        return await ApiSession.SignInAsync(api, user.Email!);
    }

    public static async Task<Guid> CreateClientAsync(this ApiSession session, string name, Guid accountManagerId, string status = "Active")
    {
        var created = await (await session.PostAsync("/api/clients", new { name, status, accountManagerId }))
            .ShouldBeJsonAsync(HttpStatusCode.Created);
        return created.GetProperty("id").GetGuid();
    }

    /// <summary>Invites a portal user for <paramref name="client"/> with <paramref name="role"/>, accepts the invitation and signs them in.</summary>
    public static async Task<ApiSession> SignInPortalUserAsync(
        this WebApplicationFactory<Program> api, ApiSession inviter, Guid client, string role)
    {
        var email = $"{Guid.NewGuid():N}@client.example";
        var roles = await (await inviter.GetAsync("/api/clients/portal-roles")).ShouldBeJsonAsync();
        var roleId = roles.EnumerateArray().Single(r => r.GetProperty("name").GetString() == role).GetProperty("id").GetGuid();
        var invited = await (await inviter.PostAsync($"/api/clients/{client}/portal-users", new
        {
            email, displayName = $"{role} Person", roleIds = new[] { roleId },
        })).ShouldBeJsonAsync(HttpStatusCode.Created);
        return await api.AcceptInvitationAndSignInAsync(invited, email);
    }

    public static async Task<ApiSession> AcceptInvitationAndSignInAsync(this WebApplicationFactory<Program> api, JsonElement invited, string email)
    {
        var token = invited.GetProperty("invitationLink").GetString()!.Split("/accept-invitation/")[1];
        using var anonymous = await ApiSession.StartAsync(api);
        (await anonymous.PostAsync($"/api/invitations/{token}/accept", new { password = "A-long-enough-pw" })).StatusCode
            .ShouldBe(HttpStatusCode.NoContent);
        return await ApiSession.SignInAsync(api, email, "A-long-enough-pw");
    }
}
