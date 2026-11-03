using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

/// <summary>Routes for candidates. Slices with rules live in their own files.</summary>
internal static class CandidateEndpoints
{
    public static void MapCandidates(this RouteGroupBuilder api)
    {
        var candidates = api.MapGroup("/candidates").WithTags("Recruitment");
        candidates.MapGet("/", ListCandidates).RequirePermission(Permissions.RecruitmentView);
        candidates.MapPost("/", AddCandidate.Handle).RequirePermission(Permissions.RecruitmentManage);
    }

    public sealed record CandidateResponse(Guid Id, string FullName, string Email, string? Phone, string? Headline, DateTimeOffset CreatedAt);

    private static async Task<Paged<CandidateResponse>> ListCandidates([AsParameters] PageRequest page, string? search, CrmDbContext db, CancellationToken ct)
    {
        var candidates = db.Candidates.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            candidates = candidates.Where(c => EF.Functions.ILike(c.FullName, term) || EF.Functions.ILike(c.Email, term));
        }

        return await candidates
            .OrderBy(c => c.FullName).ThenBy(c => c.Id)
            .Select(c => new CandidateResponse(c.Id, c.FullName, c.Email, c.Phone, c.Headline, c.CreatedAt))
            .ToPagedAsync(page, ct);
    }
}
