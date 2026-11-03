using System.Globalization;
using System.Net;
using System.Text.Json;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Staff;

public sealed class StaffApiTests(ApiFactory api)
{
    private static readonly DateOnly Today = Placements.Today;

    private static string Iso(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    [Fact]
    public async Task Staff_cost_is_shown_only_to_people_who_can_see_rates()
    {
        var placements = await Placements.StartAsync(api);
        var staff = await AddStaffAsync(placements.Admin, monthlyCost: 950m);
        using var recruiter = await api.SignInAsync(placements.Company, "Recruiter");

        var forAdmin = await (await placements.Admin.GetAsync($"/api/staff/{staff}")).ShouldBeJsonAsync();
        var forRecruiter = await (await recruiter.GetAsync($"/api/staff/{staff}")).ShouldBeJsonAsync();

        forAdmin.GetProperty("monthlyCost").GetDecimal().ShouldBe(950m);
        forRecruiter.TryGetProperty("monthlyCost", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task Only_people_who_can_see_rates_can_set_staff_cost()
    {
        var placements = await Placements.StartAsync(api);
        var staff = await AddStaffAsync(placements.Admin);
        using var manager = await api.SignInAsync(placements.Company, "Account Manager");

        await (await manager.PatchAsync($"/api/staff/{staff}", new { monthlyCost = 1200m })).ShouldBeProblemAsync(HttpStatusCode.Forbidden);
        (await manager.PatchAsync($"/api/staff/{staff}", new { phone = "+44 20 7946 0000" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Someone_without_a_current_deployment_is_on_the_bench_from_their_hire_date()
    {
        var placements = await Placements.StartAsync(api);
        var benched = await AddStaffAsync(placements.Admin, hiredOn: Today.AddDays(-30));
        var (placed, _) = await placements.PlaceAsync("Maya Lindqvist", Today.AddDays(7));

        var bench = await (await placements.Admin.GetAsync("/api/staff/bench")).ShouldBeJsonAsync();

        var entries = bench.GetProperty("items").EnumerateArray().ToList();
        entries.Select(e => e.GetProperty("staffMemberId").GetGuid()).ShouldContain(benched);
        entries.Select(e => e.GetProperty("staffMemberId").GetGuid()).ShouldNotContain(placed);
        entries.Single(e => e.GetProperty("staffMemberId").GetGuid() == benched).GetProperty("daysOnBench").GetInt32().ShouldBe(30);
    }

    [Fact]
    public async Task A_deployment_becomes_active_on_its_start_date()
    {
        var placements = await Placements.StartAsync(api);
        var (_, deployment) = await placements.PlaceAsync("Maya Lindqvist", Today.AddDays(7));

        await placements.CatchUpDeploymentsAsync(Today.AddDays(7));

        (await DeploymentAsync(placements, deployment)).GetProperty("status").GetString().ShouldBe("Active");
    }

    [Fact]
    public async Task Ending_a_deployment_needs_a_reason_and_puts_the_person_on_the_bench_after_their_last_day()
    {
        var placements = await Placements.StartAsync(api);
        var (staff, deployment) = await placements.PlaceAsync("Maya Lindqvist", Today);
        await placements.CatchUpDeploymentsAsync(Today);

        (await placements.Admin.PostAsync($"/api/deployments/{deployment}/end", new { endDate = Iso(Today.AddDays(10)) }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await placements.Admin.PostAsync($"/api/deployments/{deployment}/end", new { endDate = Iso(Today.AddDays(10)), reason = "Resigned" }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await placements.CatchUpDeploymentsAsync(Today.AddDays(11));

        var ended = await DeploymentAsync(placements, deployment);
        (ended.GetProperty("status").GetString(), ended.GetProperty("endReason").GetString()).ShouldBe(("Ended", "Resigned"));
        var bench = await (await placements.Admin.GetAsync("/api/staff/bench")).ShouldBeJsonAsync();
        bench.GetProperty("items").EnumerateArray().Select(e => e.GetProperty("staffMemberId").GetGuid()).ShouldContain(staff);
    }

    [Fact]
    public async Task Ending_with_a_replacement_asks_recruitment_for_one_person_on_the_same_rate()
    {
        var placements = await Placements.StartAsync(api);
        var (_, deployment) = await placements.PlaceAsync("Maya Lindqvist", Today);
        await placements.CatchUpDeploymentsAsync(Today);

        var ended = await (await placements.Admin.PostAsync($"/api/deployments/{deployment}/end", new
        {
            endDate = Iso(Today.AddDays(30)), reason = "Resigned", requestReplacement = true,
        })).ShouldBeJsonAsync();

        var replacement = await (await placements.Admin.GetAsync($"/api/headcount-requests/{ended.GetProperty("replacementRequestId").GetGuid()}"))
            .ShouldBeJsonAsync();
        (replacement.GetProperty("positions").GetInt32(), replacement.GetProperty("status").GetString(), replacement.GetProperty("roleTitle").GetString())
            .ShouldBe((1, "Open", "Support Agent"));
        replacement.GetProperty("replacesDeploymentId").GetGuid().ShouldBe(deployment);
    }

    [Fact]
    public async Task The_client_sees_its_current_team_without_costs()
    {
        var placements = await Placements.StartAsync(api);
        await placements.PlaceAsync("Maya Lindqvist", Today.AddDays(3));

        var team = await (await placements.Portal.GetAsync("/api/portal/team")).ShouldBeJsonAsync();

        var member = team.EnumerateArray().ShouldHaveSingleItem();
        (member.GetProperty("fullName").GetString(), member.GetProperty("roleTitle").GetString(), member.GetProperty("status").GetString())
            .ShouldBe(("Maya Lindqvist", "Support Agent", "Pending"));
        member.TryGetProperty("monthlyCost", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task An_account_manager_sees_only_deployments_with_clients_on_their_team()
    {
        var placements = await Placements.StartAsync(api);
        await placements.PlaceAsync("Maya Lindqvist", Today.AddDays(3));
        using var outsider = await api.SignInAsync(placements.Company, "Account Manager");

        var seen = await (await outsider.GetAsync("/api/deployments")).ShouldBeJsonAsync();

        seen.GetProperty("total").GetInt32().ShouldBe(0);
    }

    private static async Task<Guid> AddStaffAsync(ApiSession session, decimal? monthlyCost = null, DateOnly? hiredOn = null) =>
        (await (await session.PostAsync("/api/staff", new
        {
            fullName = "Jonah Reyes", email = $"{Guid.NewGuid():N}@harborpine.example", hiredOn = Iso(hiredOn ?? Today.AddMonths(-2)), monthlyCost,
        })).ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();

    private static async Task<JsonElement> DeploymentAsync(Placements placements, Guid deployment)
    {
        var all = await (await placements.Admin.GetAsync($"/api/deployments?clientId={placements.Client}")).ShouldBeJsonAsync();
        return all.GetProperty("items").EnumerateArray().Single(d => d.GetProperty("id").GetGuid() == deployment);
    }

    [Fact]
    public async Task Someone_on_the_bench_is_placed_on_a_client_rate()
    {
        var placements = await Placements.StartAsync(api);
        var staff = await AddStaffAsync(placements.Admin);
        var rates = await (await placements.Admin.GetAsync($"/api/contracts/current-rates?clientId={placements.Client}")).ShouldBeJsonAsync();

        var placed = await placements.Admin.PostAsync("/api/deployments", new
        {
            staffMemberId = staff, rateLineId = rates[0].GetProperty("rateLineId").GetGuid(), startDate = Iso(Today.AddDays(3)),
        });

        placed.StatusCode.ShouldBe(HttpStatusCode.Created);
        var again = await placements.Admin.PostAsync("/api/deployments", new
        {
            staffMemberId = staff, rateLineId = rates[0].GetProperty("rateLineId").GetGuid(), startDate = Iso(Today.AddDays(30)),
        });
        await again.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_hire_who_does_not_turn_up_on_the_first_day_is_a_no_show_even_after_activation()
    {
        var placements = await Placements.StartAsync(api);
        var (_, deployment) = await placements.PlaceAsync("Maya Lindqvist", Today);
        await placements.CatchUpDeploymentsAsync(Today);

        (await placements.Admin.PostAsync($"/api/deployments/{deployment}/cancel", new { })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task A_deployment_is_ended_once()
    {
        var placements = await Placements.StartAsync(api);
        var (_, deployment) = await placements.PlaceAsync("Maya Lindqvist", Today);
        await placements.CatchUpDeploymentsAsync(Today);
        var end = new { endDate = Iso(Today.AddDays(30)), reason = "Resigned", requestReplacement = true };
        await placements.Admin.PostAsync($"/api/deployments/{deployment}/end", end);

        await (await placements.Admin.PostAsync($"/api/deployments/{deployment}/end", end)).ShouldBeProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_cost_can_be_cleared()
    {
        var placements = await Placements.StartAsync(api);
        var staff = await AddStaffAsync(placements.Admin, monthlyCost: 950m);

        (await placements.Admin.PatchAsync($"/api/staff/{staff}", new { clearMonthlyCost = true })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await (await placements.Admin.GetAsync($"/api/staff/{staff}")).ShouldBeJsonAsync()).TryGetProperty("monthlyCost", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task Current_deployments_are_listed_on_their_own()
    {
        var placements = await Placements.StartAsync(api);
        var (_, ended) = await placements.PlaceAsync("Maya Lindqvist", Today.AddDays(1));
        await placements.Admin.PostAsync($"/api/deployments/{ended}/cancel", new { });
        var (_, current) = await placements.PlaceAsync("Jonah Reyes", Today.AddDays(2));

        var listed = await (await placements.Admin.GetAsync($"/api/deployments?clientId={placements.Client}&current=true")).ShouldBeJsonAsync();

        listed.GetProperty("items").EnumerateArray().Select(d => d.GetProperty("id").GetGuid()).ShouldBe([current]);
    }
}
