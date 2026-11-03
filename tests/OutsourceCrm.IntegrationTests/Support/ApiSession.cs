using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Json;
using System.Text.Json;

namespace OutsourceCrm.IntegrationTests.Support;

/// <summary>A browser-like client: keeps the session cookie and sends the antiforgery header.</summary>
public sealed class ApiSession(HttpClient client) : IDisposable
{
    public HttpClient Client { get; } = client;

    public static async Task<ApiSession> StartAsync(WebApplicationFactory<Program> api)
    {
        var session = new ApiSession(api.CreateClient());
        await session.RefreshAntiforgeryAsync();
        return session;
    }

    public static async Task<ApiSession> SignInAsync(WebApplicationFactory<Program> api, string email, string password = TestData.Password)
    {
        var session = await StartAsync(api);
        var response = await session.PostAsync("/api/auth/sign-in", new { email, password });
        response.EnsureSuccessStatusCode();
        await session.RefreshAntiforgeryAsync();
        return session;
    }

    /// <summary>Antiforgery tokens are bound to the signed-in user, so the app fetches a new one after sign-in or sign-out.</summary>
    public async Task RefreshAntiforgeryAsync()
    {
        var token = await Client.GetFromJsonAsync<JsonElement>("/api/auth/antiforgery", Ct);
        Client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        Client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", token.GetProperty("token").GetString());
    }

    public Task<HttpResponseMessage> GetAsync(string url) => Client.GetAsync(url, Ct);

    public Task<HttpResponseMessage> PostAsync(string url, object? body = null) =>
        Client.PostAsJsonAsync(url, body ?? new { }, Ct);

    public Task<HttpResponseMessage> PutAsync(string url, object body) => Client.PutAsJsonAsync(url, body, Ct);

    public Task<HttpResponseMessage> PatchAsync(string url, object body) => Client.PatchAsJsonAsync(url, body, Ct);

    public Task<HttpResponseMessage> DeleteAsync(string url) => Client.DeleteAsync(url, Ct);

    public void Dispose() => Client.Dispose();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;
}
