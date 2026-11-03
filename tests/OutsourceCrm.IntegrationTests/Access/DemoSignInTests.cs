using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using OutsourceCrm.Api.Features.Demo;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Access;

public sealed class DemoSignInTests(ApiFactory api)
{
    [Fact]
    public async Task Demo_sign_in_does_not_exist_unless_demo_mode_is_on()
    {
        using var session = await ApiSession.StartAsync(api);

        await (await session.GetAsync("/api/auth/demo-users")).ShouldBeProblemAsync(HttpStatusCode.NotFound);
        await (await session.PostAsync("/api/auth/demo-sign-in", new { email = "finance@harborpine.demo" }))
            .ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Demo_mode_lists_one_account_per_internal_role_the_other_companys_owner_and_two_portal_users()
    {
        await using var demo = await DemoApiAsync();
        using var session = await ApiSession.StartAsync(demo);

        var accounts = await (await session.GetAsync("/api/auth/demo-users")).ShouldBeJsonAsync();

        accounts.EnumerateArray().Select(a => $"{a.GetProperty("company").GetString()}: {a.GetProperty("role").GetString()}").ShouldBe(
        [
            "Harbor & Pine Outsourcing: Owner",
            "Harbor & Pine Outsourcing: Admin",
            "Harbor & Pine Outsourcing: Account Manager",
            "Harbor & Pine Outsourcing: Sales",
            "Harbor & Pine Outsourcing: Recruiter",
            "Harbor & Pine Outsourcing: Finance",
            "Harbor & Pine Outsourcing: Support Agent",
            "Meridian Talent Partners: Owner",
            "Brightwater Logistics (client portal): Client Admin",
            "Brightwater Logistics (client portal): Client Finance",
        ]);
    }

    [Fact]
    public async Task The_demo_portal_user_signs_in_to_their_client_and_sees_its_seeded_data()
    {
        await using var demo = await DemoApiAsync();
        using var session = await ApiSession.StartAsync(demo);

        await session.PostAsync("/api/auth/demo-sign-in", new { email = "rosa.field@brightwater.demo" });
        var me = await (await session.GetAsync("/api/me")).ShouldBeJsonAsync();

        me.GetProperty("kind").GetString().ShouldBe("Portal");
        me.GetProperty("client").GetProperty("name").GetString().ShouldBe("Brightwater Logistics");
        (await (await session.GetAsync("/api/portal/users")).ShouldBeJsonAsync()).GetArrayLength().ShouldBe(2);
    }

    [Fact]
    public async Task The_demo_account_manager_sees_only_the_clients_on_their_team()
    {
        await using var demo = await DemoApiAsync();
        using var session = await ApiSession.StartAsync(demo);

        await session.PostAsync("/api/auth/demo-sign-in", new { email = "accounts@harborpine.demo" });
        var clients = await (await session.GetAsync("/api/clients")).ShouldBeJsonAsync();

        clients.GetProperty("items").EnumerateArray().Select(c => c.GetProperty("name").GetString()).ShouldBe(
            ["Brightwater Logistics", "Kestrel Retail Group", "Northgate Health", "Tallis Education"]);
    }

    [Fact]
    public async Task The_demo_client_admin_sees_the_candidates_submitted_to_their_business()
    {
        await using var demo = await DemoApiAsync();
        using var session = await ApiSession.StartAsync(demo);

        await session.PostAsync("/api/auth/demo-sign-in", new { email = "rosa.field@brightwater.demo" });
        var candidates = await (await session.GetAsync("/api/portal/candidates")).ShouldBeJsonAsync();

        candidates.GetProperty("items").EnumerateArray().Select(c => c.GetProperty("candidateName").GetString())
            .ShouldBe(["Jonah Reyes", "Maya Lindqvist"], ignoreOrder: true);
    }

    [Fact]
    public async Task The_demo_client_admin_sees_the_team_placed_with_their_business()
    {
        await using var demo = await DemoApiAsync();
        using var session = await ApiSession.StartAsync(demo);

        await session.PostAsync("/api/auth/demo-sign-in", new { email = "rosa.field@brightwater.demo" });
        var team = await (await session.GetAsync("/api/portal/team")).ShouldBeJsonAsync();

        team.GetArrayLength().ShouldBeGreaterThan(10);
    }

    [Fact]
    public async Task The_demo_client_admin_sees_weeks_of_timesheets_but_no_drafts()
    {
        await using var demo = await DemoApiAsync();
        using var session = await ApiSession.StartAsync(demo);

        await session.PostAsync("/api/auth/demo-sign-in", new { email = "rosa.field@brightwater.demo" });
        var timesheets = await (await session.GetAsync("/api/portal/timesheets")).ShouldBeJsonAsync();

        // Statuses are not asserted: other tests run the deemed-approval job across every company with a fake clock.
        var statuses = timesheets.GetProperty("items").EnumerateArray().Select(t => t.GetProperty("status").GetString()).ToList();
        statuses.Count.ShouldBeGreaterThan(0);
        statuses.ShouldNotContain("Draft");
    }

    [Fact]
    public async Task The_demo_client_admin_sees_issued_invoices_and_finance_has_drafts_to_issue()
    {
        await using var demo = await DemoApiAsync();
        using var client = await ApiSession.StartAsync(demo);
        using var finance = await ApiSession.StartAsync(demo);

        await client.PostAsync("/api/auth/demo-sign-in", new { email = "rosa.field@brightwater.demo" });
        await finance.PostAsync("/api/auth/demo-sign-in", new { email = "finance@harborpine.demo" });
        var seen = await (await client.GetAsync("/api/portal/invoices")).ShouldBeJsonAsync();
        var drafts = await (await finance.GetAsync("/api/invoices?status=Draft")).ShouldBeJsonAsync();

        var statuses = seen.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("status").GetString()).ToList();
        statuses.ShouldContain("Issued");
        statuses.ShouldContain("Paid");
        statuses.ShouldNotContain("Draft");
        drafts.GetProperty("total").GetInt32().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task The_demo_support_agent_has_a_queue_with_a_breached_request_and_the_client_sees_only_its_own()
    {
        await using var demo = await DemoApiAsync();
        using var support = await ApiSession.StartAsync(demo);
        using var client = await ApiSession.StartAsync(demo);

        await support.PostAsync("/api/auth/demo-sign-in", new { email = "support@harborpine.demo" });
        await client.PostAsync("/api/auth/demo-sign-in", new { email = "rosa.field@brightwater.demo" });
        var queue = await (await support.GetAsync("/api/requests?open=true")).ShouldBeJsonAsync();
        var theirs = await (await client.GetAsync("/api/portal/requests")).ShouldBeJsonAsync();

        queue.GetProperty("items").EnumerateArray().ShouldContain(r => r.GetProperty("firstResponse").GetProperty("state").GetString() == "Breached");
        theirs.GetProperty("total").GetInt32().ShouldBe(5);
    }

    [Fact]
    public async Task The_demo_dashboards_show_a_year_of_history()
    {
        await using var demo = await DemoApiAsync();
        using var owner = await ApiSession.StartAsync(demo);

        await owner.PostAsync("/api/auth/demo-sign-in", new { email = "owner@harborpine.demo" });
        var workforce = await (await owner.GetAsync("/api/dashboards/workforce")).ShouldBeJsonAsync();
        var financial = await (await owner.GetAsync("/api/dashboards/financial")).ShouldBeJsonAsync();
        var accounts = await (await owner.GetAsync("/api/dashboards/accounts")).ShouldBeJsonAsync();

        workforce.GetProperty("placed").GetInt32().ShouldBeGreaterThan(60);
        workforce.GetProperty("headcountByMonth")[0].GetProperty("count").GetInt32().ShouldBeLessThan(workforce.GetProperty("placed").GetInt32());
        financial.GetProperty("revenueByMonth").EnumerateArray().Count(m => m.GetProperty("amount").GetDecimal() > 0).ShouldBeGreaterThan(9);
        accounts.GetProperty("clients").EnumerateArray().Single(c => c.GetProperty("name").GetString() == "Kestrel Retail Group")
            .GetProperty("colour").GetString().ShouldBe("Red");
    }

    [Fact]
    public async Task The_demo_sales_lead_sees_open_deals_in_every_stage_of_the_pipeline()
    {
        await using var demo = await DemoApiAsync();
        using var session = await ApiSession.StartAsync(demo);

        await session.PostAsync("/api/auth/demo-sign-in", new { email = "sales@harborpine.demo" });
        var forecast = await (await session.GetAsync("/api/deals/forecast")).ShouldBeJsonAsync();

        forecast.GetProperty("stages").EnumerateArray().ShouldAllBe(s => s.GetProperty("count").GetInt32() > 0);
    }

    [Fact]
    public async Task The_demo_account_manager_sees_the_renewals_due_on_their_clients()
    {
        await using var demo = await DemoApiAsync();
        using var session = await ApiSession.StartAsync(demo);

        await session.PostAsync("/api/auth/demo-sign-in", new { email = "accounts@harborpine.demo" });
        var due = await (await session.GetAsync("/api/contracts/renewals-due?window=90")).ShouldBeJsonAsync();

        due.EnumerateArray().Select(c => c.GetProperty("clientName").GetString()).ShouldBe(["Kestrel Retail Group", "Brightwater Logistics"]);
    }

    [Fact]
    public async Task A_demo_account_signs_in_with_one_click_and_gets_its_roles_permissions()
    {
        await using var demo = await DemoApiAsync();
        using var session = await ApiSession.StartAsync(demo);

        (await session.PostAsync("/api/auth/demo-sign-in", new { email = "finance@harborpine.demo" })).StatusCode
            .ShouldBe(HttpStatusCode.NoContent);
        var me = await (await session.GetAsync("/api/me")).ShouldBeJsonAsync();

        me.GetProperty("company").GetProperty("name").GetString().ShouldBe("Harbor & Pine Outsourcing");
        me.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()).ShouldContain("invoices.issue");
    }

    [Fact]
    public async Task Demo_sign_in_refuses_accounts_that_are_not_demo_accounts()
    {
        await using var demo = await DemoApiAsync();
        var company = await demo.CreateCompanyAsync();
        var realUser = await demo.CreateInternalUserAsync(company, roles: ["Owner"]);
        using var session = await ApiSession.StartAsync(demo);

        var response = await session.PostAsync("/api/auth/demo-sign-in", new { email = realUser.Email });

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    private async Task<WebApplicationFactory<Program>> DemoApiAsync()
    {
        var demo = api.WithWebHostBuilder(builder => builder.UseSetting("Demo:Enabled", "true"));
        await using var scope = demo.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync(CancellationToken.None);
        return demo;
    }
}
