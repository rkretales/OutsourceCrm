using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Staff;

/// <summary>POST /api/staff: someone hired outside recruitment. Setting their cost needs rates.view.</summary>
internal static class AddStaffMember
{
    public sealed record Request(
        [property: Required, MaxLength(200)] string FullName,
        [property: Required, EmailAddress, MaxLength(254)] string Email,
        DateOnly HiredOn,
        [property: MaxLength(50)] string? Phone = null,
        decimal? MonthlyCost = null);

    public sealed record Response(Guid Id);

    public static async Task<Created<Response>> Handle(Request request, CrmDbContext db, UserAccess access, CancellationToken ct)
    {
        if (request.MonthlyCost is not null)
        {
            await StaffCost.EnsureCanSetAsync(access, ct);
        }

        var staff = StaffMember.Add(request.FullName, request.Email, request.Phone, request.HiredOn, request.MonthlyCost);
        db.StaffMembers.Add(staff);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/staff/{staff.Id}", new Response(staff.Id));
    }
}
