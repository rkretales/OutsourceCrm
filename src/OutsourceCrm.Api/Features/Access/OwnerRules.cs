using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Access;

/// <summary>
/// The rules that stop a company locking itself out: only an Owner can make or unmake an Owner, and
/// a company always keeps at least one active Owner. Owner is the one locked role (see <see cref="Role.IsLocked"/>).
/// </summary>
internal static class OwnerRules
{
    public static Task<Role> OwnerRoleAsync(CrmDbContext db, CancellationToken ct) => db.Roles.SingleAsync(r => r.IsLocked, ct);

    public static Task<bool> IsOwnerAsync(CrmDbContext db, Guid userId, Role ownerRole, CancellationToken ct) =>
        db.UserRoles.AnyAsync(ur => ur.UserId == userId && ur.RoleId == ownerRole.Id, ct);

    /// <summary>
    /// Locks the Owner role row until the transaction ends, so two concurrent changes cannot each
    /// remove "the other" Owner and leave the company with none.
    /// </summary>
    public static async Task SerializeOwnerChangesAsync(CrmDbContext db, Role ownerRole, CancellationToken ct) =>
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM roles WHERE id = {ownerRole.Id} FOR UPDATE", ct);

    public static async Task EnsureAnotherActiveOwnerAsync(CrmDbContext db, Role ownerRole, Guid leavingUserId, CancellationToken ct)
    {
        var anotherOwner = await db.UserRoles
            .Where(ur => ur.RoleId == ownerRole.Id && ur.UserId != leavingUserId)
            .Join(db.CompanyUsers.Where(u => u.IsActive), ur => ur.UserId, u => u.Id, (_, u) => u.Id)
            .AnyAsync(ct);
        if (!anotherOwner)
        {
            throw new DomainException("A company needs at least one active Owner.");
        }
    }
}
