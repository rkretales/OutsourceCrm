using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

/// <summary>POST /api/candidates. Emails are unique in the company, ignoring case; a clash is a 409.</summary>
internal static class AddCandidate
{
    public sealed record Request(
        [property: Required, MaxLength(200)] string FullName,
        [property: Required, EmailAddress, MaxLength(254)] string Email,
        [property: MaxLength(50)] string? Phone = null,
        [property: MaxLength(200)] string? Headline = null);

    public sealed record Response(Guid Id);

    public static async Task<Created<Response>> Handle(Request request, CrmDbContext db, TimeProvider clock, CancellationToken ct)
    {
        var email = request.Email.Trim();
        // Email is citext, so this check ignores case like the unique index does, which catches the race.
        if (await db.Candidates.AnyAsync(c => c.Email == email, ct))
        {
            throw new ConflictException("Candidate already exists", $"A candidate with the email {email} already exists.");
        }

        var candidate = Candidate.Add(request.FullName, email, request.Phone, request.Headline, clock.GetUtcNow());
        db.Candidates.Add(candidate);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/candidates/{candidate.Id}", new Response(candidate.Id));
    }
}
