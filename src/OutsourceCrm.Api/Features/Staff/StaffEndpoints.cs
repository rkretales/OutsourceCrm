using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Staff;

/// <summary>Routes for staff members and the bench. Slices with rules live in their own files.</summary>
internal static class StaffEndpoints
{
    public static void MapStaff(this RouteGroupBuilder api)
    {
        var staff = api.MapGroup("/staff").WithTags("Staff");
        staff.MapGet("/", ListStaff).RequirePermission(Permissions.StaffView);
        staff.MapGet("/bench", ListBench).RequirePermission(Permissions.StaffView);
        staff.MapGet("/{id:guid}", GetStaffMember).RequirePermission(Permissions.StaffView);
        staff.MapPost("/", AddStaffMember.Handle).RequirePermission(Permissions.StaffManage);
        staff.MapPatch("/{id:guid}", ChangeStaffMember.Handle).RequirePermission(Permissions.StaffManage);
    }

    /// <summary><paramref name="MonthlyCost"/> is left out of the response for anyone without rates.view (SPEC §3: omitted, not zeroed).</summary>
    public sealed record StaffMemberResponse(
        Guid Id, string FullName, string Email, string? Phone, DateOnly HiredOn,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? MonthlyCost,
        CurrentPlacement? Placement);

    /// <summary>Where the person works now. With a client outside the caller's data scope, only that they are placed elsewhere.</summary>
    public sealed record CurrentPlacement(Guid DeploymentId, Guid? ClientId, string ClientName, string? RoleTitle, DeploymentStatus Status);

    public sealed record BenchEntry(Guid StaffMemberId, string FullName, string Email, DateOnly HiredOn, DateOnly? LastDeploymentEnded, int DaysOnBench);

    private static async Task<Paged<StaffMemberResponse>> ListStaff(
        [AsParameters] PageRequest page, string? search, CrmDbContext db, UserAccess access, CancellationToken ct)
    {
        var staff = db.StaffMembers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            staff = staff.Where(s => EF.Functions.ILike(s.FullName, term) || EF.Functions.ILike(s.Email, term));
        }

        var rows = await staff.OrderBy(s => s.FullName).ThenBy(s => s.Id).ToPagedAsync(page, ct);
        var placements = await PlacementsAsync(db, [.. rows.Items.Select(s => s.Id)], ct);
        var seesCost = await StaffCost.CanSeeAsync(access, ct);
        return new Paged<StaffMemberResponse>(
            [.. rows.Items.Select(s => ToResponse(s, placements.GetValueOrDefault(s.Id), seesCost))], rows.Page, rows.PageSize, rows.Total);
    }

    private static async Task<Results<Ok<StaffMemberResponse>, NotFound>> GetStaffMember(
        Guid id, CrmDbContext db, UserAccess access, CancellationToken ct)
    {
        var staff = await db.StaffMembers.SingleOrDefaultAsync(s => s.Id == id, ct);
        if (staff is null)
        {
            return TypedResults.NotFound();
        }

        var placements = await PlacementsAsync(db, [id], ct);
        return TypedResults.Ok(ToResponse(staff, placements.GetValueOrDefault(id), await StaffCost.CanSeeAsync(access, ct)));
    }

    /// <summary>Everyone with no pending or active deployment, longest on the bench first.</summary>
    private static async Task<Paged<BenchEntry>> ListBench(
        [AsParameters] PageRequest page, CrmDbContext db, CompanyCalendar calendar, CancellationToken ct)
    {
        var today = await calendar.TodayAsync(ct);
        // Placements with any client count, including clients outside the caller's data scope.
        var deployments = db.Deployments.IgnoreQueryFilters([CrmDbContext.ClientFilter]);
        var bench = db.StaffMembers
            .Where(s => !deployments.Where(Deployment.Current).Any(d => d.StaffMemberId == s.Id))
            .Select(s => new
            {
                s.Id, s.FullName, s.Email, s.HiredOn,
                LastEnded = deployments.Where(d => d.StaffMemberId == s.Id && d.Status == DeploymentStatus.Ended).Max(d => d.EndDate),
            })
            .OrderBy(s => s.LastEnded ?? s.HiredOn).ThenBy(s => s.Id);

        var rows = await bench.ToPagedAsync(page, ct);
        return new Paged<BenchEntry>(
            [.. rows.Items.Select(s => new BenchEntry(s.Id, s.FullName, s.Email, s.HiredOn, s.LastEnded, Bench.DaysOn(today, s.HiredOn, s.LastEnded)))],
            rows.Page, rows.PageSize, rows.Total);
    }

    /// <summary>
    /// Each staff member's current placement, if any. Placements with clients outside the caller's data scope still
    /// show (the person is not on the bench) but without the client or role.
    /// </summary>
    private static async Task<Dictionary<Guid, CurrentPlacement>> PlacementsAsync(CrmDbContext db, List<Guid> staffIds, CancellationToken ct)
    {
        var current = await db.Deployments.IgnoreQueryFilters([CrmDbContext.ClientFilter]).Where(Deployment.Current)
            .Where(d => staffIds.Contains(d.StaffMemberId))
            .Select(d => new { d.Id, d.StaffMemberId, d.Status })
            .ToListAsync(ct);
        var ids = current.Select(d => d.Id).ToList();
        var visible = await DeploymentViews.WithNames(db.Deployments.Where(d => ids.Contains(d.Id)), db).ToDictionaryAsync(d => d.Id, ct);
        return current.ToDictionary(d => d.StaffMemberId, d => visible.TryGetValue(d.Id, out var v)
            ? new CurrentPlacement(d.Id, v.ClientId, v.ClientName, v.RoleTitle, d.Status)
            : new CurrentPlacement(d.Id, null, "Another client", null, d.Status));
    }

    private static StaffMemberResponse ToResponse(StaffMember s, CurrentPlacement? placement, bool seesCost) =>
        new(s.Id, s.FullName, s.Email, s.Phone, s.HiredOn, seesCost ? s.MonthlyCost : null, placement);
}
