using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Requests;

/// <summary>
/// PATCH /api/requests/{id}: the priority and the assignee. Fields left out stay as they are; <c>unassign</c> clears the
/// assignee. A priority change re-reads the targets from creation, so time already spent still counts (ADR 0006).
/// </summary>
internal static class ChangeRequest
{
    public sealed record Request(RequestPriority? Priority = null, Guid? AssigneeId = null, bool Unassign = false);

    public static async Task<Results<NoContent, NotFound>> Handle(Guid id, Request request, CrmDbContext db, CancellationToken ct)
    {
        var clientRequest = await db.Requests.SingleOrDefaultAsync(r => r.Id == id, ct);
        if (clientRequest is null)
        {
            return TypedResults.NotFound();
        }

        if (request.Priority is { } priority)
        {
            clientRequest.ChangePriority(priority);
        }

        if (request.AssigneeId is { } assignee)
        {
            if (!await db.CompanyUsers.AnyAsync(u => u.Id == assignee && u.Kind == UserKind.Internal && u.IsActive, ct))
            {
                throw new FieldValidationException("assigneeId", ["Choose an active person at the company."]);
            }

            clientRequest.Assign(assignee);
        }
        else if (request.Unassign)
        {
            clientRequest.Assign(null);
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
