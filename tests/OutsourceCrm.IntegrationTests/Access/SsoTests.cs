using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Access;

public sealed class SsoTests(ApiFactory api)
{
    [Fact]
    public async Task Without_authentik_configured_the_sign_in_page_offers_no_sso_and_its_routes_are_missing()
    {
        using var session = await ApiSession.StartAsync(api);

        var providers = await (await session.GetAsync("/api/auth/providers")).ShouldBeJsonAsync();
        var challenge = await session.GetAsync("/api/auth/sso/authentik");

        providers.GetProperty("authentik").GetBoolean().ShouldBeFalse();
        await challenge.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task With_authentik_configured_sign_in_starts_at_the_provider()
    {
        await using var sso = api.WithWebHostBuilder(builder => builder
            .UseSetting("Authentik:Authority", "https://sso.example.test/application/o/outsourcecrm/")
            .UseSetting("Authentik:ClientId", "outsourcecrm")
            .UseSetting("Authentik:ClientSecret", "test-secret"));
        using var client = sso.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var providers = await client.GetStringAsync(new Uri("/api/auth/providers", UriKind.Relative), TestContext.Current.CancellationToken);
        var completeWithoutLogin = await client.GetAsync(new Uri("/api/auth/sso/authentik/complete", UriKind.Relative), TestContext.Current.CancellationToken);

        providers.ShouldContain("\"authentik\":true");
        completeWithoutLogin.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        completeWithoutLogin.Headers.Location!.ToString().ShouldBe("/sign-in?sso=failed");
    }

    [Fact]
    public async Task A_refusal_from_the_provider_returns_to_the_sign_in_page_instead_of_failing()
    {
        await using var sso = api.WithWebHostBuilder(builder => builder
            .UseSetting("Authentik:Authority", "https://sso.example.test/application/o/outsourcecrm/")
            .UseSetting("Authentik:ClientId", "outsourcecrm")
            .UseSetting("Authentik:ClientSecret", "test-secret"));
        using var client = sso.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var refusal = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["error"] = "invalid_request",
            ["error_description"] = "The request is otherwise malformed",
            ["state"] = "not-ours",
        });

        var callback = await client.PostAsync(new Uri("/api/auth/sso/authentik/callback", UriKind.Relative), refusal, TestContext.Current.CancellationToken);

        callback.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        callback.Headers.Location!.ToString().ShouldBe("/sign-in?sso=failed");
    }
}
