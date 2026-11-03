using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Timesheets;

/// <summary>POST /api/timesheets/{id}/submit: sends the week to the client for approval. The deemed-approval clock starts now.</summary>
internal static class SubmitTimesheet
{
    public static async Task<Results<NoContent, NotFound>> Handle(Guid id, CrmDbContext db, TimeProvider clock, CancellationToken ct)
    {
        var timesheet = await db.Timesheets.SingleOrDefaultAsync(t => t.Id == id, ct);
        if (timesheet is null)
        {
            return TypedResults.NotFound();
        }

        timesheet.Submit(clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
