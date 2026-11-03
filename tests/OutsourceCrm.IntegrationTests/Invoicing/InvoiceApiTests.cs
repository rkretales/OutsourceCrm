using System.Globalization;
using System.Net;
using System.Text.Json;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Invoicing;

public sealed class InvoiceApiTests(ApiFactory api)
{
    /// <summary>Last month: wholly in the past, so every day of it can be worked and billed.</summary>
    private static readonly DateOnly LastMonth = new DateOnly(Placements.Today.Year, Placements.Today.Month, 1).AddMonths(-1);

    private static readonly int DaysInLastMonth = DateTime.DaysInMonth(LastMonth.Year, LastMonth.Month);

    private static string Iso(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string MonthOf(DateOnly day) => day.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    [Fact]
    public async Task The_run_bills_each_per_seat_deployment_for_the_days_it_worked()
    {
        var placements = await Placements.StartAsync(api);
        await PlaceSinceAsync(placements, "Maya Lindqvist", LastMonth.AddMonths(-2));
        await PlaceSinceAsync(placements, "Jonah Reyes", LastMonth.AddDays(DaysInLastMonth - 10));

        var invoice = await RunAndGetDraftAsync(placements);

        var expected = 1900m + Math.Round(1900m * 10 / DaysInLastMonth, 2, MidpointRounding.AwayFromZero);
        invoice.GetProperty("subtotal").GetDecimal().ShouldBe(expected);
        invoice.GetProperty("lines").GetArrayLength().ShouldBe(2);
        invoice.GetProperty("status").GetString().ShouldBe("Draft");
    }

    [Fact]
    public async Task Seat_days_after_the_contract_ends_are_not_billed_and_the_draft_says_so()
    {
        var placements = await Placements.StartAsync(api);
        await PlaceSinceAsync(placements, "Maya Lindqvist", LastMonth.AddMonths(-2));
        var contract = (await (await placements.Admin.GetAsync($"/api/contracts?clientId={placements.Client}")).ShouldBeJsonAsync())
            .GetProperty("items")[0].GetProperty("id").GetGuid();
        var terms = await (await placements.Admin.GetAsync($"/api/contracts/{contract}")).ShouldBeJsonAsync();
        (await placements.Admin.PatchAsync($"/api/contracts/{contract}", new
        {
            startDate = terms.GetProperty("startDate").GetString(), endDate = Iso(LastMonth.AddDays(9)), paymentTermsDays = 30,
            autoRenew = false, renewalTermMonths = 12,
        })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var invoice = await RunAndGetDraftAsync(placements);

        invoice.GetProperty("subtotal").GetDecimal().ShouldBe(Math.Round(1900m * 10 / DaysInLastMonth, 2, MidpointRounding.AwayFromZero));
        invoice.GetProperty("warnings").EnumerateArray().ShouldHaveSingleItem().GetString()!.ShouldContain("after the contract ended");
    }

    [Fact]
    public async Task The_run_bills_approved_hours_and_warns_about_hours_still_waiting()
    {
        var placements = await Placements.StartHourlyAsync(api);
        var maya = await PlaceSinceAsync(placements, "Maya Lindqvist", LastMonth.AddMonths(-2));
        var monday = FirstMondayOf(LastMonth);
        await TimesheetAsync(placements, maya, monday, approve: true);
        await TimesheetAsync(placements, maya, monday.AddDays(7), approve: false);

        var invoice = await RunAndGetDraftAsync(placements);

        var hours = invoice.GetProperty("lines").EnumerateArray().ShouldHaveSingleItem();
        (hours.GetProperty("kind").GetString(), hours.GetProperty("quantity").GetDecimal(), hours.GetProperty("amount").GetDecimal())
            .ShouldBe(("Hours", 40m, 740m));
        invoice.GetProperty("warnings").EnumerateArray().ShouldHaveSingleItem().GetString()!.ShouldContain("40 hours");
    }

    [Fact]
    public async Task Re_running_rebuilds_the_draft_keeps_manual_lines_and_does_not_bill_hours_twice()
    {
        var placements = await Placements.StartHourlyAsync(api);
        var maya = await PlaceSinceAsync(placements, "Maya Lindqvist", LastMonth.AddMonths(-2));
        await TimesheetAsync(placements, maya, FirstMondayOf(LastMonth), approve: true);
        var draft = await RunAndGetDraftAsync(placements);
        var id = draft.GetProperty("id").GetGuid();
        (await placements.Admin.PostAsync($"/api/invoices/{id}/lines", new { description = "Laptop shipping", quantity = 1, unitPrice = 85m })).StatusCode
            .ShouldBe(HttpStatusCode.Created);

        var again = await RunAndGetDraftAsync(placements);

        again.GetProperty("id").GetGuid().ShouldBe(id);
        again.GetProperty("subtotal").GetDecimal().ShouldBe(740m + 85m);
    }

    [Fact]
    public async Task Issuing_numbers_invoices_in_order_and_hours_on_an_issued_invoice_are_not_billed_again()
    {
        var placements = await Placements.StartHourlyAsync(api);
        var maya = await PlaceSinceAsync(placements, "Maya Lindqvist", LastMonth.AddMonths(-2));
        await TimesheetAsync(placements, maya, FirstMondayOf(LastMonth), approve: true);
        var id = (await RunAndGetDraftAsync(placements)).GetProperty("id").GetGuid();

        var issued = await (await (await FinanceAsync(placements)).PostAsync($"/api/invoices/{id}/issue", new { })).ShouldBeJsonAsync();
        var rerun = await (await placements.Admin.PostAsync("/api/invoice-runs", new { month = MonthOf(LastMonth) })).ShouldBeJsonAsync();

        issued.GetProperty("number").GetString().ShouldBe($"INV-{Placements.Today.Year}-0001");
        issued.GetProperty("dueOn").GetString().ShouldBe(Iso(Placements.Today.AddDays(30)));
        rerun.GetProperty("drafts").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task A_month_that_has_not_started_cannot_be_run()
    {
        var placements = await Placements.StartAsync(api);

        await (await placements.Admin.PostAsync("/api/invoice-runs", new { month = MonthOf(Placements.Today.AddMonths(1)) }))
            .ShouldBeProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Voiding_releases_the_hours_so_the_next_run_bills_them_again_under_a_new_number()
    {
        var placements = await Placements.StartHourlyAsync(api);
        var maya = await PlaceSinceAsync(placements, "Maya Lindqvist", LastMonth.AddMonths(-2));
        await TimesheetAsync(placements, maya, FirstMondayOf(LastMonth), approve: true);
        var first = (await RunAndGetDraftAsync(placements)).GetProperty("id").GetGuid();
        await (await FinanceAsync(placements)).PostAsync($"/api/invoices/{first}/issue", new { });

        (await (await FinanceAsync(placements)).PostAsync($"/api/invoices/{first}/void", new { })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var second = await RunAndGetDraftAsync(placements);
        var reissued = await (await (await FinanceAsync(placements)).PostAsync($"/api/invoices/{second.GetProperty("id").GetGuid()}/issue", new { })).ShouldBeJsonAsync();

        second.GetProperty("subtotal").GetDecimal().ShouldBe(740m);
        reissued.GetProperty("number").GetString().ShouldBe($"INV-{Placements.Today.Year}-0002");
    }

    [Fact]
    public async Task Payment_needs_a_date_and_the_client_sees_issued_invoices_only()
    {
        var placements = await Placements.StartAsync(api);
        await PlaceSinceAsync(placements, "Maya Lindqvist", LastMonth.AddMonths(-2));
        var id = (await RunAndGetDraftAsync(placements)).GetProperty("id").GetGuid();
        using var client = await api.SignInPortalUserAsync(placements.Admin, placements.Client, "Client Admin");
        var beforeIssue = await (await client.GetAsync("/api/portal/invoices")).ShouldBeJsonAsync();
        await (await FinanceAsync(placements)).PostAsync($"/api/invoices/{id}/issue", new { });

        (await (await FinanceAsync(placements)).PostAsync($"/api/invoices/{id}/payment", new { })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await (await FinanceAsync(placements)).PostAsync($"/api/invoices/{id}/payment", new { paidOn = Iso(Placements.Today) })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        beforeIssue.GetProperty("items").GetArrayLength().ShouldBe(0);
        var seen = await (await client.GetAsync($"/api/portal/invoices/{id}")).ShouldBeJsonAsync();
        seen.GetProperty("status").GetString().ShouldBe("Paid");
    }

    [Fact]
    public async Task Only_finance_can_issue()
    {
        var placements = await Placements.StartAsync(api);
        await PlaceSinceAsync(placements, "Maya Lindqvist", LastMonth.AddMonths(-2));
        var id = (await RunAndGetDraftAsync(placements)).GetProperty("id").GetGuid();
        using var manager = await api.SignInAsync(placements.Company, "Account Manager");

        await (await manager.PostAsync($"/api/invoices/{id}/issue", new { })).ShouldBeProblemAsync(HttpStatusCode.Forbidden);
    }

    /// <summary>Only Finance holds invoices.issue; Admin deliberately does not.</summary>
    private async Task<ApiSession> FinanceAsync(Placements placements) => _finance ??= await api.SignInAsync(placements.Company, "Finance");

    private ApiSession? _finance;

    private static DateOnly FirstMondayOf(DateOnly first) => first.AddDays(((int)DayOfWeek.Monday - (int)first.DayOfWeek + 7) % 7);

    private static async Task<Guid> PlaceSinceAsync(Placements placements, string name, DateOnly start)
    {
        var (_, deployment) = await placements.PlaceAsync(name, Placements.Today);
        await placements.BackdateAsync(deployment, start);
        return deployment;
    }

    /// <summary>A Monday-to-Friday week of 8 hours, sent to the client and, when asked, approved by them.</summary>
    private static async Task TimesheetAsync(Placements placements, Guid deployment, DateOnly monday, bool approve)
    {
        var id = (await (await placements.Admin.PostAsync("/api/timesheets", new
        {
            deploymentId = deployment, weekStart = Iso(monday), hours = new decimal[] { 8, 8, 8, 8, 8, 0, 0 },
        })).ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();
        (await placements.Admin.PostAsync($"/api/timesheets/{id}/submit", new { })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        if (approve)
        {
            (await placements.Portal.PostAsync($"/api/portal/timesheets/{id}/approve", new { })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }
    }

    /// <summary>Runs last month's invoices and returns the one draft (each test company has one client with one contract).</summary>
    private static async Task<JsonElement> RunAndGetDraftAsync(Placements placements)
    {
        var run = await (await placements.Admin.PostAsync("/api/invoice-runs", new { month = MonthOf(LastMonth) })).ShouldBeJsonAsync();
        var id = run.GetProperty("drafts").EnumerateArray().ShouldHaveSingleItem().GetGuid();
        return await (await placements.Admin.GetAsync($"/api/invoices/{id}")).ShouldBeJsonAsync();
    }
}
