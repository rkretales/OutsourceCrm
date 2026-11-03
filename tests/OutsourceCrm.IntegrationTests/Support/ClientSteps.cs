using System.Net;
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
}
