using System.Net;
using System.Text.Json;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Recruitment;

public sealed class HeadcountRequestApiTests(ApiFactory api)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task A_request_for_a_role_on_the_rate_card_opens_on_that_rate()
    {
        var (admin, client, _) = await ClientWithContractAsync("Senior Developer");

        var created = await (await admin.PostAsync("/api/headcount-requests", new { clientId = client, roleTitle = "Senior Developer", positions = 2 }))
            .ShouldBeJsonAsync(HttpStatusCode.Created);
        var request = await GetAsync(admin, created.GetProperty("id").GetGuid());

        request.GetProperty("status").GetString().ShouldBe("Open");
        request.GetProperty("positions").GetInt32().ShouldBe(2);
        request.GetProperty("clientName").GetString().ShouldBe("Brightwater Logistics");
        admin.Dispose();
    }

    [Fact]
    public async Task A_request_awaiting_a_contract_opens_when_the_role_is_added_to_the_rate_card()
    {
        var (admin, client, _) = await ClientWithContractAsync("Senior Developer");
        var id = (await (await admin.PostAsync("/api/headcount-requests", new { clientId = client, roleTitle = "QA Analyst", positions = 1 }))
            .ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();
        (await GetAsync(admin, id)).GetProperty("status").GetString().ShouldBe("AwaitingContract");
        var contract = (await (await admin.GetAsync($"/api/contracts?clientId={client}")).ShouldBeJsonAsync()).GetProperty("items")[0].GetProperty("id").GetGuid();

        await admin.PostAsync($"/api/contracts/{contract}/rate-lines", new
        {
            roleTitle = "QA Analyst", billingModel = "Hourly", rate = 18.5m, effectiveFrom = Today.AddMonths(-1),
        });

        (await GetAsync(admin, id)).GetProperty("status").GetString().ShouldBe("Open");
        admin.Dispose();
    }

    [Fact]
    public async Task A_cancelled_request_cannot_be_cancelled_again()
    {
        var (admin, client, _) = await ClientWithContractAsync("Senior Developer");
        var id = (await (await admin.PostAsync("/api/headcount-requests", new { clientId = client, roleTitle = "Senior Developer", positions = 1 }))
            .ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();

        (await admin.PostAsync($"/api/headcount-requests/{id}/cancel", new { })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await GetAsync(admin, id)).GetProperty("status").GetString().ShouldBe("Cancelled");
        await (await admin.PostAsync($"/api/headcount-requests/{id}/cancel", new { })).ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        admin.Dispose();
    }

    [Fact]
    public async Task A_client_manager_asks_for_staff_from_the_portal_and_sees_only_their_own_requests()
    {
        var (admin, client, _) = await ClientWithContractAsync("Senior Developer");
        var other = await admin.CreateClientAsync($"Kestrel Retail {Guid.NewGuid():N}", await MeAsync(admin));
        await admin.PostAsync("/api/headcount-requests", new { clientId = other, roleTitle = "Analyst", positions = 1 });
        using var portal = await api.SignInPortalUserAsync(admin, client, "Client Manager");

        var created = await portal.PostAsync("/api/portal/headcount-requests", new { roleTitle = "Senior Developer", positions = 3 });
        var mine = await (await portal.GetAsync("/api/portal/headcount-requests")).ShouldBeJsonAsync();

        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var only = mine.GetProperty("items").EnumerateArray().ShouldHaveSingleItem();
        (only.GetProperty("roleTitle").GetString(), only.GetProperty("status").GetString()).ShouldBe(("Senior Developer", "Open"));
        admin.Dispose();
    }

    [Fact]
    public async Task A_recruiter_sees_requests_but_an_account_manager_cannot_raise_them()
    {
        var (admin, client, company) = await ClientWithContractAsync("Senior Developer");
        using var recruiter = await api.SignInAsync(company, "Recruiter");
        using var manager = await api.SignInAsync(company, "Account Manager");

        (await recruiter.GetAsync("/api/headcount-requests")).StatusCode.ShouldBe(HttpStatusCode.OK);
        await (await manager.PostAsync("/api/headcount-requests", new { clientId = client, roleTitle = "Analyst", positions = 1 }))
            .ShouldBeProblemAsync(HttpStatusCode.Forbidden);
        admin.Dispose();
    }

    private async Task<(ApiSession Admin, Guid Client, OutsourceCrm.Api.Features.Access.Company Company)> ClientWithContractAsync(string role)
    {
        var company = await api.CreateCompanyAsync();
        var admin = await api.SignInAsync(company, "Admin");
        var client = await admin.CreateClientAsync("Brightwater Logistics", await MeAsync(admin));
        (await admin.PostAsync("/api/contracts", new
        {
            clientId = client, startDate = Today.AddYears(-1), endDate = Today.AddYears(1), paymentTermsDays = 30, autoRenew = false,
            rateLines = new[] { new { roleTitle = role, billingModel = "PerSeatMonthly", rate = 4200m, effectiveFrom = Today.AddYears(-1) } },
        })).StatusCode.ShouldBe(HttpStatusCode.Created);
        return (admin, client, company);
    }

    private static async Task<Guid> MeAsync(ApiSession session) =>
        (await (await session.GetAsync("/api/me")).ShouldBeJsonAsync()).GetProperty("id").GetGuid();

    private static async Task<JsonElement> GetAsync(ApiSession session, Guid id) =>
        await (await session.GetAsync($"/api/headcount-requests/{id}")).ShouldBeJsonAsync();
}
