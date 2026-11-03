using System.Globalization;
using System.Net;
using System.Text.Json;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Dashboards;

public sealed class DashboardApiTests(ApiFactory api)
{
    private static string Iso(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    [Fact]
    public async Task A_client_with_an_overdue_invoice_is_amber_and_says_why()
    {
        var placements = await Placements.StartAsync(api);
        await OverdueInvoiceAsync(placements);

        var client = await (await placements.Admin.GetAsync($"/api/clients/{placements.Client}")).ShouldBeJsonAsync();

        client.GetProperty("health").GetProperty("colour").GetString().ShouldBe("Amber");
        client.GetProperty("health").GetProperty("reasons")[0].GetString().ShouldBe("1 invoice overdue");
    }

    [Fact]
    public async Task A_health_override_needs_a_note_and_wins_for_now()
    {
        var placements = await Placements.StartAsync(api);
        await OverdueInvoiceAsync(placements);

        var blank = await placements.Admin.PostAsync($"/api/clients/{placements.Client}/health-override", new { colour = "Green", note = "" });
        (await placements.Admin.PostAsync($"/api/clients/{placements.Client}/health-override", new { colour = "Green", note = "Payment promised on a call" }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await blank.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        var health = (await (await placements.Admin.GetAsync($"/api/clients/{placements.Client}")).ShouldBeJsonAsync()).GetProperty("health");
        (health.GetProperty("colour").GetString(), health.GetProperty("isOverridden").GetBoolean()).ShouldBe(("Green", true));
    }

    [Fact]
    public async Task The_workforce_dashboard_counts_people_placed_starting_and_on_the_bench()
    {
        var placements = await Placements.StartAsync(api);
        var (_, active) = await placements.PlaceAsync("Maya Lindqvist", Placements.Today);
        await placements.BackdateAsync(active, Placements.Today.AddMonths(-3));
        await placements.PlaceAsync("Jonah Reyes", Placements.Today.AddDays(10));
        await placements.Admin.PostAsync("/api/staff", new { fullName = "Ana Costa", email = $"{Guid.NewGuid():N}@x.example", hiredOn = Iso(Placements.Today.AddDays(-5)) });

        var workforce = await (await placements.Admin.GetAsync("/api/dashboards/workforce")).ShouldBeJsonAsync();

        (workforce.GetProperty("placed").GetInt32(), workforce.GetProperty("startingSoon").GetInt32(), workforce.GetProperty("onBench").GetInt32())
            .ShouldBe((1, 1, 1));
        workforce.GetProperty("headcountByMonth").GetArrayLength().ShouldBe(12);
    }

    [Fact]
    public async Task The_financial_dashboard_shows_margin_only_to_people_who_can_see_rates()
    {
        var placements = await Placements.StartAsync(api);
        var (staff, deployment) = await placements.PlaceAsync("Maya Lindqvist", Placements.Today);
        await placements.BackdateAsync(deployment, Placements.Today.AddMonths(-3));
        await placements.Admin.PatchAsync($"/api/staff/{staff}", new { monthlyCost = 1000m });
        using var finance = await api.SignInAsync(placements.Company, "Finance");

        var financial = await (await finance.GetAsync("/api/dashboards/financial")).ShouldBeJsonAsync();

        var lastMonth = financial.GetProperty("lastMonth");
        lastMonth.GetProperty("billable").GetDecimal().ShouldBe(1900m);
        lastMonth.GetProperty("staffCost").GetDecimal().ShouldBe(1000m);
        lastMonth.GetProperty("marginPercent").GetDecimal().ShouldBe(47.4m);
        financial.GetProperty("revenueByMonth").GetArrayLength().ShouldBe(12);
    }

    [Fact]
    public async Task Last_months_seat_billing_follows_a_rate_change_within_the_month()
    {
        var placements = await Placements.StartAsync(api);
        var (_, deployment) = await placements.PlaceAsync("Maya Lindqvist", Placements.Today);
        await placements.BackdateAsync(deployment, Placements.Today.AddMonths(-3));
        var contract = (await (await placements.Admin.GetAsync($"/api/contracts?clientId={placements.Client}")).ShouldBeJsonAsync())
            .GetProperty("items")[0].GetProperty("id").GetGuid();
        var line = (await (await placements.Admin.GetAsync($"/api/contracts/{contract}")).ShouldBeJsonAsync()).GetProperty("rateLines")[0].GetProperty("id").GetGuid();
        var lastMonth = new DateOnly(Placements.Today.Year, Placements.Today.Month, 1).AddMonths(-1);
        var days = DateTime.DaysInMonth(lastMonth.Year, lastMonth.Month);
        (await placements.Admin.PatchAsync($"/api/rate-lines/{line}", new { effectiveTo = Iso(lastMonth.AddDays(14)) })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await placements.Admin.PostAsync($"/api/contracts/{contract}/rate-lines", new
        {
            roleTitle = "Support Agent", billingModel = "PerSeatMonthly", rate = 2900m, effectiveFrom = Iso(lastMonth.AddDays(15)),
        })).StatusCode.ShouldBe(HttpStatusCode.Created);

        var financial = await (await placements.Admin.GetAsync("/api/dashboards/financial")).ShouldBeJsonAsync();

        // 15 days at 1,900 a month and the rest at 2,900, each prorated by calendar day.
        var expected = Math.Round(1900m * 15 / days, 2, MidpointRounding.AwayFromZero) + Math.Round(2900m * (days - 15) / days, 2, MidpointRounding.AwayFromZero);
        financial.GetProperty("lastMonth").GetProperty("billable").GetDecimal().ShouldBe(expected);
    }

    [Fact]
    public async Task The_sales_dashboard_shows_the_forecast_and_the_win_rate()
    {
        var placements = await Placements.StartAsync(api);
        using var sales = await api.SignInAsync(placements.Company, "Sales");
        var me = (await (await sales.GetAsync("/api/me")).ShouldBeJsonAsync()).GetProperty("id").GetGuid();
        var won = await OpenDealAsync(sales, placements.Client, me);
        var lost = await OpenDealAsync(sales, placements.Client, me);
        await OpenDealAsync(sales, placements.Client, me);
        await sales.PostAsync($"/api/deals/{won}/win", new { });
        await sales.PostAsync($"/api/deals/{lost}/lose", new { reason = "Budget" });

        var dashboard = await (await sales.GetAsync("/api/dashboards/sales")).ShouldBeJsonAsync();

        dashboard.GetProperty("winRatePercent").GetDecimal().ShouldBe(50m);
        dashboard.GetProperty("openDeals").GetInt32().ShouldBe(1);
        dashboard.GetProperty("weightedForecast").GetDecimal().ShouldBe(420m);
    }

    [Fact]
    public async Task The_portal_home_sums_up_what_needs_the_client()
    {
        var placements = await Placements.StartAsync(api);
        await placements.PlaceAsync("Maya Lindqvist", Placements.Today.AddDays(5));
        await placements.Portal.PostAsync("/api/portal/requests", new { title = "Desk", category = "General", priority = "P3", body = "Need a desk." });

        var home = await (await placements.Portal.GetAsync("/api/portal/home")).ShouldBeJsonAsync();

        (home.GetProperty("team").GetInt32(), home.GetProperty("startingSoon").GetInt32(), home.GetProperty("openRequests").GetInt32()).ShouldBe((1, 1, 1));
        home.GetProperty("invoicesDue").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Dashboards_need_their_permissions()
    {
        var placements = await Placements.StartAsync(api);
        using var recruiter = await api.SignInAsync(placements.Company, "Recruiter");

        await (await recruiter.GetAsync("/api/dashboards/financial")).ShouldBeProblemAsync(HttpStatusCode.Forbidden);
        await (await recruiter.GetAsync("/api/dashboards/accounts")).ShouldBeProblemAsync(HttpStatusCode.Forbidden);
    }

    /// <summary>A per-seat placement since three months ago, last month's invoice issued with its due date already passed.</summary>
    private async Task OverdueInvoiceAsync(Placements placements)
    {
        var (_, deployment) = await placements.PlaceAsync("Maya Lindqvist", Placements.Today);
        await placements.BackdateAsync(deployment, Placements.Today.AddMonths(-3));
        var month = new DateOnly(Placements.Today.Year, Placements.Today.Month, 1).AddMonths(-1).ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var run = await (await placements.Admin.PostAsync("/api/invoice-runs", new { month })).ShouldBeJsonAsync();
        var invoice = run.GetProperty("drafts")[0].GetGuid();
        using var finance = await api.SignInAsync(placements.Company, "Finance");
        (await finance.PostAsync($"/api/invoices/{invoice}/issue", new { })).StatusCode.ShouldBe(HttpStatusCode.OK);
        await placements.MakeOverdueAsync(invoice, daysOverdue: 5);
    }

    private static async Task<Guid> OpenDealAsync(ApiSession session, Guid client, Guid owner) =>
        (await (await session.PostAsync("/api/deals", new
        {
            clientId = client, kind = "Expansion", title = "More support", ownerId = owner, seats = 2, roleTitle = "Support Agent", monthlyRate = 2100m,
            expectedCloseDate = Iso(Placements.Today.AddMonths(1)),
        })).ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();
}
