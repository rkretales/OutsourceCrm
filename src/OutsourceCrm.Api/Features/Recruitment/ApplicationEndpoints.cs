using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

/// <summary>Routes for applications. Slices with rules live in their own files.</summary>
internal static class ApplicationEndpoints
{
    public static void MapApplications(this RouteGroupBuilder api)
    {
        api.MapGet("/headcount-requests/{id:guid}/applications", ListForRequest).WithTags("Recruitment").RequirePermission(Permissions.RecruitmentView);
        api.MapPost("/headcount-requests/{id:guid}/applications", ApplyToRequest.Handle).WithTags("Recruitment").RequirePermission(Permissions.RecruitmentManage);

        var applications = api.MapGroup("/applications").WithTags("Recruitment").RequirePermission(Permissions.RecruitmentManage);
        applications.MapPost("/{id:guid}/stage", MoveApplicationStage.Handle);
        applications.MapPost("/{id:guid}/reject", CloseApplication.Reject);
        applications.MapPost("/{id:guid}/withdraw", CloseApplication.Withdraw);
        applications.MapPost("/{id:guid}/hire", HireApplication.Handle);
    }

    public sealed record ApplicationResponse(
        Guid Id, Guid HeadcountRequestId, Guid CandidateId, string CandidateName, string CandidateEmail, string? CandidateHeadline,
        ApplicationStage Stage, string? Reason, bool ClientApproved, DateTimeOffset StageChangedAt);

    /// <summary>A request's applications, furthest along first. Unpaged: a request has a short list of candidates.</summary>
    private static async Task<IReadOnlyList<ApplicationResponse>> ListForRequest(Guid id, CrmDbContext db, CancellationToken ct)
    {
        var rows = await db.Applications
            .Where(a => a.HeadcountRequestId == id)
            .Join(db.Candidates, a => a.CandidateId, c => c.Id, (a, c) => new { Application = a, Candidate = c })
            .ToListAsync(ct);
        return [.. rows
            .OrderByDescending(r => r.Application.IsOpen).ThenByDescending(r => r.Application.Stage).ThenBy(r => r.Candidate.FullName)
            .Select(r => new ApplicationResponse(
                r.Application.Id, r.Application.HeadcountRequestId, r.Candidate.Id, r.Candidate.FullName, r.Candidate.Email,
                r.Candidate.Headline, r.Application.Stage, r.Application.Reason, r.Application.ClientApprovedAt is not null,
                r.Application.StageChangedAt))];
    }
}
