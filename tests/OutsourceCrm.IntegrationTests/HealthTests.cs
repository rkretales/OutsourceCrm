using System.Net;

namespace OutsourceCrm.IntegrationTests;

public sealed class HealthTests(ApiFactory api)
{
    [Fact]
    public async Task Health_is_healthy_when_the_database_is_reachable()
    {
        using var client = api.CreateClient();

        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("Healthy");
    }
}
