using Microsoft.EntityFrameworkCore;

namespace OutsourceCrm.Api.Infrastructure.Persistence;

public static class Transactions
{
    /// <summary>
    /// Runs <paramref name="work"/> in one database transaction. The connection uses a retrying
    /// execution strategy, which only allows a hand-opened transaction when the whole unit can be retried.
    /// </summary>
    public static Task<T> InTransactionAsync<T>(this CrmDbContext db, Func<Task<T>> work, CancellationToken ct) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var result = await work();
            await transaction.CommitAsync(ct);
            return result;
        });
}
