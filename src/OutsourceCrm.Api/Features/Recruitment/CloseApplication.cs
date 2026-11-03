using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Recruitment;

/// <summary>POST /api/applications/{id}/reject and /withdraw: ends an application, with the reason.</summary>
internal static class CloseApplication
{
    public sealed record Request([property: MaxLength(500)] string Reason);

    public static Task<Results<NoContent, NotFound>> Reject(Guid id, Request request, CrmDbContext db, TimeProvider clock, CancellationToken ct) =>
        CloseAsync(id, db, a => a.Reject(request.Reason, clock.GetUtcNow()), ct);

    public static Task<Results<NoContent, NotFound>> Withdraw(Guid id, Request request, CrmDbContext db, TimeProvider clock, CancellationToken ct) =>
        CloseAsync(id, db, a => a.Withdraw(request.Reason, clock.GetUtcNow()), ct);

    private static async Task<Results<NoContent, NotFound>> CloseAsync(Guid id, CrmDbContext db, Action<Application> close, CancellationToken ct)
    {
        var application = await db.Applications.SingleOrDefaultAsync(a => a.Id == id, ct);
        if (application is null)
        {
            return TypedResults.NotFound();
        }

        close(application);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
