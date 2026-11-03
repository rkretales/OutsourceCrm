using System.Globalization;
using System.Net;
using System.Text.Json;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Timesheets;

public sealed class TimesheetApiTests(ApiFactory api)
{
    private static readonly DateOnly NextMonday = NextMondayAfter(Placements.Today);

    private static DateOnly NextMondayAfter(DateOnly day)
    {
        var days = ((int)DayOfWeek.Monday - (int)day.DayOfWeek + 7) % 7;
        return day.AddDays(days == 0 ? 7 : days);
    }

    private static string Iso(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static readonly decimal[] FullWeek = [8, 8, 8, 8, 8, 0, 0];

    [Fact]
    public async Task A_week_of_hours_is_entered_then_submitted_and_can_no_longer_be_edited()
    {
        var (placements, deployment) = await HourlyPlacementAsync();

        var id = await CreateAsync(placements.Admin, deployment, FullWeek);
        var draft = await GetAsync(placements.Admin, id);
        (await placements.Admin.PostAsync($"/api/timesheets/{id}/submit", new { })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var edit = await placements.Admin.PutAsync($"/api/timesheets/{id}", new { hours = new decimal[] { 8, 8, 8, 8, 7, 0, 0 } });

        (draft.GetProperty("status").GetString(), draft.GetProperty("totalHours").GetDecimal()).ShouldBe(("Draft", 40m));
        await edit.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        (await GetAsync(placements.Admin, id)).GetProperty("status").GetString().ShouldBe("Submitted");
    }

    [Fact]
    public async Task Timesheets_are_only_for_deployments_billed_by_the_hour()
    {
        var placements = await Placements.StartAsync(api);
        var (_, deployment) = await placements.PlaceAsync("Maya Lindqvist", NextMonday);

        var response = await placements.Admin.PostAsync("/api/timesheets", new { deploymentId = deployment, weekStart = Iso(NextMonday), hours = FullWeek });

        (await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("deploymentId", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task A_deployment_has_one_timesheet_a_week()
    {
        var (placements, deployment) = await HourlyPlacementAsync();
        await CreateAsync(placements.Admin, deployment, FullWeek);

        var again = await placements.Admin.PostAsync("/api/timesheets", new { deploymentId = deployment, weekStart = Iso(NextMonday), hours = FullWeek });

        await again.ShouldBeProblemAsync(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Hours_on_days_before_the_deployment_starts_are_refused()
    {
        var (placements, deployment) = await HourlyPlacementAsync(start: NextMonday.AddDays(2));

        var response = await placements.Admin.PostAsync("/api/timesheets", new { deploymentId = deployment, weekStart = Iso(NextMonday), hours = FullWeek });

        (await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("hours[0]", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task A_long_week_is_saved_with_a_warning()
    {
        var (placements, deployment) = await HourlyPlacementAsync();

        var id = await CreateAsync(placements.Admin, deployment, [11, 11, 11, 11, 11, 0, 0]);

        (await GetAsync(placements.Admin, id)).GetProperty("isLongWeek").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task The_client_approves_a_submitted_timesheet_and_never_sees_drafts()
    {
        var (placements, deployment) = await HourlyPlacementAsync();
        var submitted = await CreateAsync(placements.Admin, deployment, FullWeek);
        await placements.Admin.PostAsync($"/api/timesheets/{submitted}/submit", new { });
        var (_, other) = await placements.PlaceAsync("Jonah Reyes", NextMonday);
        var draft = await CreateAsync(placements.Admin, other, FullWeek);

        var seen = await (await placements.Portal.GetAsync("/api/portal/timesheets")).ShouldBeJsonAsync();
        (await placements.Portal.PostAsync($"/api/portal/timesheets/{submitted}/approve", new { })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        seen.GetProperty("items").EnumerateArray().Select(t => t.GetProperty("id").GetGuid()).ShouldBe([submitted]);
        (await GetAsync(placements.Admin, submitted)).GetProperty("status").GetString().ShouldBe("Approved");
        await (await placements.Portal.PostAsync($"/api/portal/timesheets/{draft}/approve", new { })).ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_rejected_timesheet_comes_back_for_correction_with_the_client_comment()
    {
        var (placements, deployment) = await HourlyPlacementAsync();
        var id = await CreateAsync(placements.Admin, deployment, FullWeek);
        await placements.Admin.PostAsync($"/api/timesheets/{id}/submit", new { });

        var blank = await placements.Portal.PostAsync($"/api/portal/timesheets/{id}/reject", new { comment = "" });
        (await placements.Portal.PostAsync($"/api/portal/timesheets/{id}/reject", new { comment = "Friday was a public holiday" })).StatusCode
            .ShouldBe(HttpStatusCode.NoContent);
        (await placements.Admin.PutAsync($"/api/timesheets/{id}", new { hours = new decimal[] { 8, 8, 8, 8, 0, 0, 0 } })).StatusCode
            .ShouldBe(HttpStatusCode.NoContent);

        await blank.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        var corrected = await GetAsync(placements.Admin, id);
        (corrected.GetProperty("status").GetString(), corrected.GetProperty("totalHours").GetDecimal(), corrected.GetProperty("rejectionComment").GetString())
            .ShouldBe(("Draft", 32m, "Friday was a public holiday"));
    }

    [Fact]
    public async Task A_timesheet_the_client_leaves_too_long_is_deemed_approved()
    {
        var (placements, deployment) = await HourlyPlacementAsync();
        var id = await CreateAsync(placements.Admin, deployment, FullWeek);
        await placements.Admin.PostAsync($"/api/timesheets/{id}/submit", new { });

        await placements.DeemApprovalsAsync(DateTimeOffset.UtcNow.AddDays(6));
        (await GetAsync(placements.Admin, id)).GetProperty("status").GetString().ShouldBe("Submitted");
        await placements.DeemApprovalsAsync(DateTimeOffset.UtcNow.AddDays(7).AddMinutes(5));

        var approved = await GetAsync(placements.Admin, id);
        (approved.GetProperty("status").GetString(), approved.GetProperty("deemedApproved").GetBoolean()).ShouldBe(("Approved", true));
    }

    private async Task<(Placements Placements, Guid Deployment)> HourlyPlacementAsync(DateOnly? start = null)
    {
        var placements = await Placements.StartHourlyAsync(api);
        var (_, deployment) = await placements.PlaceAsync("Maya Lindqvist", start ?? NextMonday);
        return (placements, deployment);
    }

    private static async Task<Guid> CreateAsync(ApiSession session, Guid deployment, decimal[] hours) =>
        (await (await session.PostAsync("/api/timesheets", new { deploymentId = deployment, weekStart = Iso(NextMonday), hours }))
            .ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();

    private static async Task<JsonElement> GetAsync(ApiSession session, Guid id) =>
        await (await session.GetAsync($"/api/timesheets/{id}")).ShouldBeJsonAsync();
}
