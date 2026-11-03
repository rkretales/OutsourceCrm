using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Staff;

/// <summary>
/// PATCH /api/staff/{id}: fields left out of the body are left as they are; an empty phone clears it, and
/// <c>clearMonthlyCost</c> clears the cost. Changing the cost needs rates.view.
/// </summary>
internal static class ChangeStaffMember
{
    public sealed record Request(
        [property: MaxLength(200)] string? FullName = null,
        [property: EmailAddress, MaxLength(254)] string? Email = null,
        [property: MaxLength(50)] string? Phone = null,
        decimal? MonthlyCost = null,
        bool ClearMonthlyCost = false);

    public static async Task<Results<NoContent, NotFound>> Handle(Guid id, Request request, CrmDbContext db, UserAccess access, CancellationToken ct)
    {
        var staff = await db.StaffMembers.SingleOrDefaultAsync(s => s.Id == id, ct);
        if (staff is null)
        {
            return TypedResults.NotFound();
        }

        if (request.MonthlyCost is not null || request.ClearMonthlyCost)
        {
            await StaffCost.EnsureCanSetAsync(access, ct);
            staff.SetMonthlyCost(request.ClearMonthlyCost ? null : request.MonthlyCost);
        }

        staff.ChangeDetails(request.FullName ?? staff.FullName, request.Email ?? staff.Email, request.Phone ?? staff.Phone);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
