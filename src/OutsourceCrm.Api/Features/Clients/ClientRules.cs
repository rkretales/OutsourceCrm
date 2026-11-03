using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Clients;

/// <summary>Checks that need the database, shared by the client slices.</summary>
internal static class ClientRules
{
    /// <summary>Client names are unique per company, including clients outside the caller's data scope.</summary>
    public static async Task EnsureNameIsFreeAsync(CrmDbContext db, string name, Guid? exceptId, CancellationToken ct)
    {
        var trimmed = name.Trim();
        // Name is citext, so this comparison ignores case like the unique index does.
        if (await db.Clients.IgnoreQueryFilters([CrmDbContext.ClientFilter]).AnyAsync(c => c.Name == trimmed && c.Id != exceptId, ct))
        {
            throw new ConflictException("Client name in use", $"A client called \"{trimmed}\" already exists.");
        }
    }

    /// <summary>Account managers and team members must be active internal users of the company.</summary>
    public static async Task EnsureInternalUsersAsync(CrmDbContext db, IReadOnlyCollection<Guid> userIds, string field, CancellationToken ct)
    {
        var found = await db.CompanyUsers.CountAsync(u => userIds.Contains(u.Id) && u.Kind == UserKind.Internal && u.IsActive, ct);
        if (found != userIds.Distinct().Count())
        {
            throw new FieldValidationException(field, ["Choose active internal users of this company."]);
        }
    }
}
