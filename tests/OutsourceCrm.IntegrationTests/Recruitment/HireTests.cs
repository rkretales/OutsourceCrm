using System.Net;
using System.Text.Json;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Recruitment;

public sealed class HireTests(ApiFactory api)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task Hiring_creates_a_staff_member_and_a_pending_deployment_on_the_request_rate()
    {
        var hiring = await HiringAsync(positions: 1);
        var application = await hiring.OfferAsync(await hiring.AddCandidateAsync("Maya Lindqvist"), hiring.Request);

        var hired = await (await hiring.Admin.PostAsync($"/api/applications/{application}/hire", new { startDate = Today.AddDays(14) }))
            .ShouldBeJsonAsync();

        hired.GetProperty("deploymentStatus").GetString().ShouldBe("Pending");
        hired.GetProperty("startDate").GetString().ShouldBe(Today.AddDays(14).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        (await RequestAsync(hiring)).GetProperty("status").GetString().ShouldBe("Filled");
    }

    [Fact]
    public async Task A_filled_request_hires_no_one_else()
    {
        var hiring = await HiringAsync(positions: 1);
        var first = await hiring.OfferAsync(await hiring.AddCandidateAsync("Maya Lindqvist"), hiring.Request);
        var second = await hiring.OfferAsync(await hiring.AddCandidateAsync("Jonah Reyes"), hiring.Request);
        await hiring.Admin.PostAsync($"/api/applications/{first}/hire", new { startDate = Today.AddDays(7) });

        var again = await hiring.Admin.PostAsync($"/api/applications/{second}/hire", new { startDate = Today.AddDays(7) });

        (await again.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString()!.ShouldContain("filled");
    }

    [Fact]
    public async Task A_no_show_withdraws_the_hire_and_reopens_the_position()
    {
        var hiring = await HiringAsync(positions: 1);
        var application = await hiring.OfferAsync(await hiring.AddCandidateAsync("Maya Lindqvist"), hiring.Request);
        var hired = await (await hiring.Admin.PostAsync($"/api/applications/{application}/hire", new { startDate = Today.AddDays(7) })).ShouldBeJsonAsync();

        (await hiring.Admin.PostAsync($"/api/deployments/{hired.GetProperty("deploymentId").GetGuid()}/cancel", new { })).StatusCode
            .ShouldBe(HttpStatusCode.NoContent);

        var request = await RequestAsync(hiring);
        (request.GetProperty("status").GetString(), request.GetProperty("hires").GetInt32()).ShouldBe(("Open", 0));
        var listed = (await (await hiring.Admin.GetAsync($"/api/headcount-requests/{hiring.Request}/applications")).ShouldBeJsonAsync())
            .EnumerateArray().ShouldHaveSingleItem();
        (listed.GetProperty("stage").GetString(), listed.GetProperty("reason").GetString()).ShouldBe(("Withdrawn", "No-show"));
    }

    [Fact]
    public async Task A_former_hire_on_the_bench_is_redeployed_rather_than_hired_again()
    {
        var hiring = await HiringAsync(positions: 1);
        var candidate = await hiring.AddCandidateAsync("Maya Lindqvist");
        var first = await (await hiring.Admin.PostAsync($"/api/applications/{await hiring.OfferAsync(candidate, hiring.Request)}/hire",
            new { startDate = Today.AddDays(7) })).ShouldBeJsonAsync();
        await hiring.Admin.PostAsync($"/api/deployments/{first.GetProperty("deploymentId").GetGuid()}/cancel", new { });
        var secondRequest = await hiring.RaiseRequestAsync(1);

        var second = await (await hiring.Admin.PostAsync($"/api/applications/{await hiring.OfferAsync(candidate, secondRequest)}/hire",
            new { startDate = Today.AddDays(21) })).ShouldBeJsonAsync();

        second.GetProperty("staffMemberId").GetGuid().ShouldBe(first.GetProperty("staffMemberId").GetGuid());
    }

    [Fact]
    public async Task Only_a_candidate_with_an_offer_can_be_hired()
    {
        var hiring = await HiringAsync(positions: 1);
        var application = (await (await hiring.Admin.PostAsync($"/api/headcount-requests/{hiring.Request}/applications",
            new { candidateId = await hiring.AddCandidateAsync("Maya Lindqvist") })).ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();

        await (await hiring.Admin.PostAsync($"/api/applications/{application}/hire", new { startDate = Today.AddDays(7) }))
            .ShouldBeProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_start_date_the_client_rate_does_not_cover_is_refused()
    {
        var hiring = await HiringAsync(positions: 1);
        var application = await hiring.OfferAsync(await hiring.AddCandidateAsync("Maya Lindqvist"), hiring.Request);

        var response = await hiring.Admin.PostAsync($"/api/applications/{application}/hire", new { startDate = Today.AddYears(2) });

        (await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("startDate", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task A_request_with_a_hire_waiting_to_start_cannot_be_cancelled()
    {
        var hiring = await HiringAsync(positions: 2);
        var application = await hiring.OfferAsync(await hiring.AddCandidateAsync("Maya Lindqvist"), hiring.Request);
        await hiring.Admin.PostAsync($"/api/applications/{application}/hire", new { startDate = Today.AddDays(7) });

        await (await hiring.Admin.PostAsync($"/api/headcount-requests/{hiring.Request}/cancel", new { })).ShouldBeProblemAsync(HttpStatusCode.BadRequest);
    }

    private static async Task<JsonElement> RequestAsync(Hiring hiring) =>
        await (await hiring.Admin.GetAsync($"/api/headcount-requests/{hiring.Request}")).ShouldBeJsonAsync();

    private async Task<Hiring> HiringAsync(int positions)
    {
        var company = await api.CreateCompanyAsync();
        var admin = await api.SignInAsync(company, "Admin");
        var manager = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var client = await admin.CreateClientAsync("Brightwater Logistics", manager.Id);
        await admin.PostAsync("/api/contracts", new
        {
            clientId = client, startDate = Today.AddYears(-1), endDate = Today.AddYears(1), paymentTermsDays = 30, autoRenew = false,
            rateLines = new[] { new { roleTitle = "Support Agent", billingModel = "PerSeatMonthly", rate = 1900m, effectiveFrom = Today.AddYears(-1) } },
        });
        var hiring = new Hiring(admin, client, await api.SignInPortalUserAsync(admin, client, "Client Manager"));
        hiring.Request = await hiring.RaiseRequestAsync(positions);
        return hiring;
    }

    private sealed class Hiring(ApiSession admin, Guid client, ApiSession portal)
    {
        public ApiSession Admin { get; } = admin;
        public Guid Request { get; set; }

        public async Task<Guid> RaiseRequestAsync(int positions) =>
            (await (await Admin.PostAsync("/api/headcount-requests", new { clientId = client, roleTitle = "Support Agent", positions }))
                .ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();

        public async Task<Guid> AddCandidateAsync(string name) =>
            (await (await Admin.PostAsync("/api/candidates", new { fullName = name, email = $"{Guid.NewGuid():N}@people.example" }))
                .ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();

        /// <summary>Takes a candidate through to Offer on <paramref name="request"/>, with the client's approval.</summary>
        public async Task<Guid> OfferAsync(Guid candidate, Guid request)
        {
            var application = (await (await Admin.PostAsync($"/api/headcount-requests/{request}/applications", new { candidateId = candidate }))
                .ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();
            await Admin.PostAsync($"/api/applications/{application}/stage", new { stage = "SubmittedToClient" });
            await portal.PostAsync($"/api/portal/applications/{application}/approve", new { });
            (await Admin.PostAsync($"/api/applications/{application}/stage", new { stage = "Offer" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
            return application;
        }
    }
}
