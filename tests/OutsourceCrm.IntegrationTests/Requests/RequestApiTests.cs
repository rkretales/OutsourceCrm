using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using OutsourceCrm.Api.Features.Requests;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Requests;

public sealed class RequestApiTests(ApiFactory api)
{
    [Fact]
    public async Task A_client_raises_a_request_the_company_answers_and_the_client_reply_reopens_it()
    {
        var placements = await Placements.StartAsync(api);
        var id = await RaiseFromPortalAsync(placements, "P3");

        (await placements.Admin.PostAsync($"/api/requests/{id}/messages", new { body = "Which model would you like?", internalNote = false })).StatusCode
            .ShouldBe(HttpStatusCode.Created);
        (await placements.Admin.PostAsync($"/api/requests/{id}/status", new { status = "WaitingOnClient" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await placements.Portal.PostAsync($"/api/portal/requests/{id}/messages", new { body = "The 14-inch one, please." })).StatusCode
            .ShouldBe(HttpStatusCode.Created);

        var request = await GetAsync(placements.Admin, id);
        request.GetProperty("status").GetString().ShouldBe("Open");
        request.GetProperty("firstResponse").GetProperty("state").GetString().ShouldBe("Met");
        request.GetProperty("messages").GetArrayLength().ShouldBe(3);
    }

    [Fact]
    public async Task Internal_notes_never_reach_the_client()
    {
        var placements = await Placements.StartAsync(api);
        var id = await RaiseFromPortalAsync(placements, "P3");

        await placements.Admin.PostAsync($"/api/requests/{id}/messages", new { body = "Check the budget with finance first", internalNote = true });
        var seen = await (await placements.Portal.GetAsync($"/api/portal/requests/{id}")).ShouldBeJsonAsync();

        seen.GetProperty("messages").EnumerateArray().Select(m => m.GetProperty("body").GetString()).ShouldBe(["Can Jonah get a laptop by Monday?"]);
    }

    [Fact]
    public async Task Waiting_on_the_client_without_a_reply_is_refused()
    {
        var placements = await Placements.StartAsync(api);
        var id = await RaiseFromPortalAsync(placements, "P3");

        await (await placements.Admin.PostAsync($"/api/requests/{id}/status", new { status = "WaitingOnClient" })).ShouldBeProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task The_client_contract_can_set_its_own_targets()
    {
        var placements = await Placements.StartAsync(api);
        var contract = (await (await placements.Admin.GetAsync($"/api/contracts?clientId={placements.Client}")).ShouldBeJsonAsync())
            .GetProperty("items")[0].GetProperty("id").GetGuid();
        var terms = await (await placements.Admin.GetAsync($"/api/contracts/{contract}")).ShouldBeJsonAsync();
        (await placements.Admin.PatchAsync($"/api/contracts/{contract}", new
        {
            startDate = terms.GetProperty("startDate").GetString(), endDate = terms.GetProperty("endDate").GetString(), paymentTermsDays = 30,
            autoRenew = false, renewalTermMonths = 12,
            slaOverrides = new[] { new { priority = "P2", firstResponseHours = 2, resolutionHours = 12 } },
        })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var request = await GetAsync(placements.Admin, await RaiseFromPortalAsync(placements, "P2"));

        request.GetProperty("firstResponse").GetProperty("targetHours").GetDouble().ShouldBe(2);
        request.GetProperty("resolution").GetProperty("targetHours").GetDouble().ShouldBe(12);
    }

    [Fact]
    public async Task A_breach_is_recorded_when_the_watch_sees_it_and_survives_a_priority_change()
    {
        var placements = await Placements.StartAsync(api);
        var id = await RaiseFromPortalAsync(placements, "P1");

        await WatchAsync(DateTimeOffset.UtcNow.AddHours(2));
        (await placements.Admin.PatchAsync($"/api/requests/{id}", new { priority = "P4" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var request = await GetAsync(placements.Admin, id);
        request.GetProperty("firstResponse").GetProperty("breachedAt").ValueKind.ShouldNotBe(JsonValueKind.Null);
        request.GetProperty("priority").GetString().ShouldBe("P4");
    }

    [Fact]
    public async Task A_request_resolved_a_week_ago_closes_itself()
    {
        var placements = await Placements.StartAsync(api);
        var id = await RaiseFromPortalAsync(placements, "P3");
        await placements.Admin.PostAsync($"/api/requests/{id}/status", new { status = "Resolved" });

        await WatchAsync(DateTimeOffset.UtcNow.AddDays(7).AddMinutes(5));

        (await GetAsync(placements.Admin, id)).GetProperty("status").GetString().ShouldBe("Closed");
    }

    [Fact]
    public async Task An_account_manager_sees_requests_only_from_clients_on_their_team()
    {
        var placements = await Placements.StartAsync(api);
        await RaiseFromPortalAsync(placements, "P3");
        using var outsider = await api.SignInAsync(placements.Company, "Account Manager");

        var seen = await (await outsider.GetAsync("/api/requests")).ShouldBeJsonAsync();

        seen.GetProperty("total").GetInt32().ShouldBe(0);
    }

    [Fact]
    public async Task Requests_can_be_raised_for_a_client_and_assigned()
    {
        var placements = await Placements.StartAsync(api);
        var me = (await (await placements.Admin.GetAsync("/api/me")).ShouldBeJsonAsync()).GetProperty("id").GetGuid();

        var created = await (await placements.Admin.PostAsync("/api/requests", new
        {
            clientId = placements.Client, title = "Offboard Maya", category = "Offboarding", priority = "P2", body = "Last day is Friday.",
        })).ShouldBeJsonAsync(HttpStatusCode.Created);
        var id = created.GetProperty("id").GetGuid();
        (await placements.Admin.PatchAsync($"/api/requests/{id}", new { assigneeId = me })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await GetAsync(placements.Admin, id)).GetProperty("assignee").GetProperty("id").GetGuid().ShouldBe(me);
    }

    [Fact]
    public async Task The_client_does_not_see_who_at_the_company_holds_its_request()
    {
        var placements = await Placements.StartAsync(api);
        var me = (await (await placements.Admin.GetAsync("/api/me")).ShouldBeJsonAsync()).GetProperty("id").GetGuid();
        var id = await RaiseFromPortalAsync(placements, "P3");
        await placements.Admin.PatchAsync($"/api/requests/{id}", new { assigneeId = me });

        var seen = await (await placements.Portal.GetAsync($"/api/portal/requests/{id}")).ShouldBeJsonAsync();
        var listed = await (await placements.Portal.GetAsync("/api/portal/requests")).ShouldBeJsonAsync();

        seen.GetProperty("assignee").ValueKind.ShouldBe(JsonValueKind.Null);
        listed.GetProperty("items")[0].GetProperty("assignee").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task A_resolved_request_keeps_its_priority()
    {
        var placements = await Placements.StartAsync(api);
        var id = await RaiseFromPortalAsync(placements, "P3");
        await placements.Admin.PostAsync($"/api/requests/{id}/status", new { status = "Resolved" });

        await (await placements.Admin.PatchAsync($"/api/requests/{id}", new { priority = "P1" })).ShouldBeProblemAsync(HttpStatusCode.BadRequest);
    }

    private async Task WatchAsync(DateTimeOffset moment)
    {
        await using var scope = api.Services.CreateAsyncScope();
        await ActivatorUtilities.CreateInstance<SlaWatch>(scope.ServiceProvider, new FakeTimeProvider(moment)).RunAsync(CancellationToken.None);
    }

    private static async Task<Guid> RaiseFromPortalAsync(Placements placements, string priority) =>
        (await (await placements.Portal.PostAsync("/api/portal/requests", new
        {
            title = "Laptop for the new starter", category = "General", priority, body = "Can Jonah get a laptop by Monday?",
        })).ShouldBeJsonAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid();

    private static async Task<JsonElement> GetAsync(ApiSession session, Guid id) =>
        await (await session.GetAsync($"/api/requests/{id}")).ShouldBeJsonAsync();
}
