using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Auth;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

/// <summary>Routes for candidates. Adding one checks that the email is free, so it lives here with the reads.</summary>
internal static class CandidateEndpoints
{
    public static void MapCandidates(this RouteGroupBuilder api)
    {
        var candidates = api.MapGroup("/candidates").WithTags("Recruitment");
        candidates.MapGet("/", ListCandidates).RequirePermission(Permissions.RecruitmentView);
        candidates.MapPost("/", AddCandidate).RequirePermission(Permissions.RecruitmentManage);
    }

    public sealed record CandidateResponse(Guid Id, string FullName, string Email, string? Phone, string? Headline, DateTimeOffset CreatedAt);

    public sealed record AddCandidateRequest(
        [property: Required, MaxLength(200)] string FullName,
        [property: Required, EmailAddress, MaxLength(254)] string Email,
        [property: MaxLength(50)] string? Phone = null,
        [property: MaxLength(200)] string? Headline = null);

    public sealed record AddedCandidate(Guid Id);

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

    private static async Task<Created<AddedCandidate>> AddCandidate(AddCandidateRequest request, CrmDbContext db, TimeProvider clock, CancellationToken ct)
    {
        var email = request.Email.Trim();
        // Email is citext, so this check ignores case like the unique index does.
        if (await db.Candidates.AnyAsync(c => c.Email == email, ct))
        {
            throw new ConflictException("Candidate already exists", $"A candidate with the email {email} already exists.");
        }

        var candidate = Candidate.Add(request.FullName, email, request.Phone, request.Headline, clock.GetUtcNow());
        db.Candidates.Add(candidate);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/candidates/{candidate.Id}", new AddedCandidate(candidate.Id));
    }
}
