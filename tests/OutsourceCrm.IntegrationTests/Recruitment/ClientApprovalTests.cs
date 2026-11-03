using System.Net;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Recruitment;

public sealed class ClientApprovalTests(ApiFactory api)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task The_client_sees_only_candidates_submitted_to_them()
    {
        var hiring = await HiringAsync();
        var submitted = await hiring.ApplyAsync("Maya Lindqvist", stage: "SubmittedToClient");
        await hiring.ApplyAsync("Jonah Reyes", stage: "Screening");

        var seen = await (await hiring.Portal.GetAsync("/api/portal/candidates")).ShouldBeJsonAsync();

        var only = seen.GetProperty("items").EnumerateArray().ShouldHaveSingleItem();
        only.GetProperty("applicationId").GetGuid().ShouldBe(submitted);
        only.GetProperty("candidateName").GetString().ShouldBe("Maya Lindqvist");
        only.TryGetProperty("candidateEmail", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task Approval_by_the_client_lets_recruitment_make_an_offer()
    {
        var hiring = await HiringAsync();
        var application = await hiring.ApplyAsync("Maya Lindqvist", stage: "SubmittedToClient");

        (await hiring.Portal.PostAsync($"/api/portal/applications/{application}/approve", new { })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await hiring.Recruiter.PostAsync($"/api/applications/{application}/stage", new { stage = "Offer" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task A_client_decline_rejects_the_candidate_for_good()
    {
        var hiring = await HiringAsync();
        var application = await hiring.ApplyAsync("Maya Lindqvist", stage: "ClientInterview");

        (await hiring.Portal.PostAsync($"/api/portal/applications/{application}/decline", new { })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var listed = await (await hiring.Recruiter.GetAsync($"/api/headcount-requests/{hiring.Request}/applications")).ShouldBeJsonAsync();
        var declined = listed.EnumerateArray().ShouldHaveSingleItem();
        (declined.GetProperty("stage").GetString(), declined.GetProperty("reason").GetString()).ShouldBe(("Rejected", "Declined by client"));
    }

    [Fact]
    public async Task A_client_cannot_act_on_a_candidate_not_yet_submitted_or_for_another_client()
    {
        var hiring = await HiringAsync();
        var early = await hiring.ApplyAsync("Jonah Reyes", stage: "Screening");
        var elsewhere = await HiringAsync();
        var theirs = await elsewhere.ApplyAsync("Ana Costa", stage: "SubmittedToClient");

        await (await hiring.Portal.PostAsync($"/api/portal/applications/{early}/approve", new { })).ShouldBeProblemAsync(HttpStatusCode.NotFound);
        await (await hiring.Portal.PostAsync($"/api/portal/applications/{theirs}/approve", new { })).ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_candidate_holds_one_offer_at_a_time()
    {
        var hiring = await HiringAsync();
        var candidate = await hiring.AddCandidateAsync("Maya Lindqvist");
        var first = await hiring.ApplyAsync(candidate, "SubmittedToClient");
        var secondRequest = await hiring.RaiseRequestAsync();
        var second = await hiring.ApplyAsync(candidate, "SubmittedToClient", secondRequest);
        await hiring.Portal.PostAsync($"/api/portal/applications/{first}/approve", new { });
        await hiring.Portal.PostAsync($"/api/portal/applications/{second}/approve", new { });
        await hiring.Recruiter.PostAsync($"/api/applications/{first}/stage", new { stage = "Offer" });

        var secondOffer = await hiring.Recruiter.PostAsync($"/api/applications/{second}/stage", new { stage = "Offer" });

        await secondOffer.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
    }

    private async Task<Hiring> HiringAsync()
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
        var hiring = new Hiring(company, client, admin, await api.SignInAsync(company, "Recruiter"), await api.SignInPortalUserAsync(admin, client, "Client Manager"));
        hiring.Request = await hiring.RaiseRequestAsync();
        return hiring;
    }

    private sealed class Hiring(Company company, Guid client, ApiSession admin, ApiSession recruiter, ApiSession portal)
    {
        public Company Company { get; } = company;
        public ApiSession Recruiter { get; } = recruiter;
        public ApiSession Portal { get; } = portal;
        public Guid Request { get; set; }

        public async Task<Guid> RaiseRequestAsync() =>
            (await (await admin.PostAsync("/api/headcount-requests", new { clientId = client, roleTitle = "Support Agent", positions = 2 }))
                .ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();

        public async Task<Guid> AddCandidateAsync(string name) =>
            (await (await Recruiter.PostAsync("/api/candidates", new { fullName = name, email = $"{Guid.NewGuid():N}@people.example" }))
                .ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();

        public async Task<Guid> ApplyAsync(string name, string stage) => await ApplyAsync(await AddCandidateAsync(name), stage);

        public async Task<Guid> ApplyAsync(Guid candidate, string stage, Guid? request = null)
        {
            var application = (await (await Recruiter.PostAsync($"/api/headcount-requests/{request ?? Request}/applications", new { candidateId = candidate }))
                .ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();
            if (stage != "Sourced")
            {
                (await Recruiter.PostAsync($"/api/applications/{application}/stage", new { stage })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
            }

            return application;
        }
    }
}
