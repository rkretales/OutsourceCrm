using System.Net;
using System.Text.Json;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Recruitment;

public sealed class ApplicationApiTests(ApiFactory api)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task Candidate_emails_are_unique_in_a_company_ignoring_case()
    {
        var (recruiter, _) = await RecruitingAsync();
        var email = $"{Guid.NewGuid():N}@people.example";

        await AddCandidateAsync(recruiter, email);
        var again = await recruiter.PostAsync("/api/candidates", new { fullName = "Someone Else", email = email.ToUpperInvariant() });

        await again.ShouldBeProblemAsync(HttpStatusCode.Conflict);
        recruiter.Dispose();
    }

    [Fact]
    public async Task A_candidate_applies_to_a_request_and_moves_forward_through_the_stages()
    {
        var (recruiter, request) = await RecruitingAsync();
        var candidate = await AddCandidateAsync(recruiter);

        var application = await ApplyAsync(recruiter, request, candidate);
        (await recruiter.PostAsync($"/api/applications/{application}/stage", new { stage = "InternalInterview" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var backwards = await recruiter.PostAsync($"/api/applications/{application}/stage", new { stage = "Screening" });

        await backwards.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        var listed = (await ApplicationsAsync(recruiter, request)).ShouldHaveSingleItem();
        listed.GetProperty("stage").GetString().ShouldBe("InternalInterview");
        listed.GetProperty("candidateName").GetString().ShouldBe("Maya Lindqvist");
        recruiter.Dispose();
    }

    [Fact]
    public async Task An_offer_waits_for_the_client_to_approve()
    {
        var (recruiter, request) = await RecruitingAsync();
        var application = await ApplyAsync(recruiter, request, await AddCandidateAsync(recruiter));
        await recruiter.PostAsync($"/api/applications/{application}/stage", new { stage = "SubmittedToClient" });

        var offer = await recruiter.PostAsync($"/api/applications/{application}/stage", new { stage = "Offer" });

        (await offer.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString()!.ShouldContain("approve");
        recruiter.Dispose();
    }

    [Fact]
    public async Task A_candidate_applies_to_a_request_only_once()
    {
        var (recruiter, request) = await RecruitingAsync();
        var candidate = await AddCandidateAsync(recruiter);
        await ApplyAsync(recruiter, request, candidate);

        var again = await recruiter.PostAsync($"/api/headcount-requests/{request}/applications", new { candidateId = candidate });

        await again.ShouldBeProblemAsync(HttpStatusCode.Conflict);
        recruiter.Dispose();
    }

    [Fact]
    public async Task Rejecting_needs_a_reason_and_closes_the_application()
    {
        var (recruiter, request) = await RecruitingAsync();
        var application = await ApplyAsync(recruiter, request, await AddCandidateAsync(recruiter));

        var blank = await recruiter.PostAsync($"/api/applications/{application}/reject", new { reason = "" });
        (await recruiter.PostAsync($"/api/applications/{application}/reject", new { reason = "Not enough experience" })).StatusCode
            .ShouldBe(HttpStatusCode.NoContent);

        await blank.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        var listed = (await ApplicationsAsync(recruiter, request)).ShouldHaveSingleItem();
        (listed.GetProperty("stage").GetString(), listed.GetProperty("reason").GetString()).ShouldBe(("Rejected", "Not enough experience"));
        recruiter.Dispose();
    }

    [Fact]
    public async Task Cancelling_a_request_withdraws_its_open_applications()
    {
        var (recruiter, request) = await RecruitingAsync();
        await ApplyAsync(recruiter, request, await AddCandidateAsync(recruiter));

        await recruiter.PostAsync($"/api/headcount-requests/{request}/cancel", new { });

        var listed = (await ApplicationsAsync(recruiter, request)).ShouldHaveSingleItem();
        (listed.GetProperty("stage").GetString(), listed.GetProperty("reason").GetString()).ShouldBe(("Withdrawn", "Request cancelled"));
        recruiter.Dispose();
    }

    [Fact]
    public async Task Candidates_can_be_searched_by_name_or_email()
    {
        var (recruiter, _) = await RecruitingAsync();
        await AddCandidateAsync(recruiter);

        var found = await (await recruiter.GetAsync("/api/candidates?search=lindq")).ShouldBeJsonAsync();

        found.GetProperty("items").EnumerateArray().ShouldHaveSingleItem().GetProperty("fullName").GetString().ShouldBe("Maya Lindqvist");
        recruiter.Dispose();
    }

    /// <summary>A recruiter, and an open request for a client whose contract covers the role.</summary>
    private async Task<(ApiSession Recruiter, Guid Request)> RecruitingAsync()
    {
        var company = await api.CreateCompanyAsync();
        using var admin = await api.SignInAsync(company, "Admin");
        var manager = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var client = await admin.CreateClientAsync("Brightwater Logistics", manager.Id);
        await admin.PostAsync("/api/contracts", new
        {
            clientId = client, startDate = Today.AddYears(-1), endDate = Today.AddYears(1), paymentTermsDays = 30, autoRenew = false,
            rateLines = new[] { new { roleTitle = "Support Agent", billingModel = "PerSeatMonthly", rate = 1900m, effectiveFrom = Today.AddYears(-1) } },
        });
        var request = await (await admin.PostAsync("/api/headcount-requests", new { clientId = client, roleTitle = "Support Agent", positions = 2 }))
            .ShouldBeJsonAsync(HttpStatusCode.Created);
        return (await api.SignInAsync(company, "Recruiter"), request.GetProperty("id").GetGuid());
    }

    private static async Task<Guid> AddCandidateAsync(ApiSession session, string? email = null) =>
        (await (await session.PostAsync("/api/candidates", new
        {
            fullName = "Maya Lindqvist", email = email ?? $"{Guid.NewGuid():N}@people.example", phone = "+46 70 123 4567", headline = "Support lead, 6 years",
        })).ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();

    private static async Task<Guid> ApplyAsync(ApiSession session, Guid request, Guid candidate) =>
        (await (await session.PostAsync($"/api/headcount-requests/{request}/applications", new { candidateId = candidate }))
            .ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();

    private static async Task<List<JsonElement>> ApplicationsAsync(ApiSession session, Guid request) =>
        [.. (await (await session.GetAsync($"/api/headcount-requests/{request}/applications")).ShouldBeJsonAsync()).EnumerateArray()];
}
