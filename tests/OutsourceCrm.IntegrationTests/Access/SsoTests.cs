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
}
