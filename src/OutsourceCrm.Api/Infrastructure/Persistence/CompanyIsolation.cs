using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OutsourceCrm.Api.Infrastructure.Auth;

namespace OutsourceCrm.Api.Infrastructure.Persistence;

/// <summary>Marks an entity that belongs to one company. Every such entity is isolated automatically (ADR 0001).</summary>
public interface ICompanyOwned
{
    Guid CompanyId { get; }
}

/// <summary>
/// The company whose data the current unit of work may see: the signed-in user's, or one entered
/// explicitly by work that runs outside a request (seeding, background jobs). With neither, it is
/// null and every company-owned query returns nothing, so forgetting to set it fails closed.
/// </summary>
public sealed class CompanyScope(CurrentUser currentUser)
{
    private Guid? _entered;

    public Guid? CompanyId => _entered ?? (currentUser.IsAuthenticated ? currentUser.CompanyId : null);

    /// <summary>True while system code (seeding, a job, an anonymous flow) has entered a company explicitly.</summary>
    public bool IsEntered => _entered is not null;

    public IDisposable Enter(Guid companyId)
    {
        var previous = _entered;
        _entered = companyId;
        return new Exit(() => _entered = previous);
    }

    private sealed class Exit(Action restore) : IDisposable
    {
        public void Dispose() => restore();
    }
}

/// <summary>
/// Stamps the scope's company on new company-owned rows and refuses to write a row that belongs to
/// another company. A violation is a programming error, so it throws rather than returning a 4xx.
/// </summary>
internal sealed class CompanyIsolationInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Enforce(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Enforce(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private static void Enforce(DbContext? context)
    {
        if (context is not CrmDbContext db)
        {
            return;
        }

        var scope = db.CurrentCompanyId;
        foreach (var entry in db.ChangeTracker.Entries<ICompanyOwned>())
        {
            var companyId = entry.Property(e => e.CompanyId);
            switch (entry.State)
            {
                case EntityState.Added when companyId.CurrentValue == Guid.Empty:
                    companyId.CurrentValue = scope
                        ?? throw new InvalidOperationException($"A new {entry.Metadata.ClrType.Name} has no company and no company scope is set.");
                    break;
                case EntityState.Added when scope is { } current && companyId.CurrentValue != current:
                    throw CrossCompanyWrite(entry.Metadata.ClrType);
                // Changing an existing row needs a scope, and it must be that row's company. New rows
                // without a scope are allowed when they name their company: that is how a company is provisioned.
                case EntityState.Modified or EntityState.Deleted:
                    if (scope is null)
                    {
                        throw new InvalidOperationException($"Refused to change a {entry.Metadata.ClrType.Name} with no company scope set.");
                    }

                    // Compare values, not IsModified: Identity's UpdateAsync marks every column modified.
                    if (companyId.CurrentValue != companyId.OriginalValue || companyId.OriginalValue != scope)
                    {
                        throw CrossCompanyWrite(entry.Metadata.ClrType);
                    }

                    break;
            }
        }
    }

    private static InvalidOperationException CrossCompanyWrite(Type type) =>
        new($"Refused to write a {type.Name} that belongs to another company.");
}
