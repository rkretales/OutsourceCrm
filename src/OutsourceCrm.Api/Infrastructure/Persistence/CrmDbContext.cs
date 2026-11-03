using System.Reflection;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;

namespace OutsourceCrm.Api.Infrastructure.Persistence;

/// <summary>
/// The single EF Core context. It derives from <see cref="IdentityUserContext{TUser,TKey}"/> rather than
/// <c>IdentityDbContext</c> because roles are this system's own (ADR 0002), not ASP.NET Core Identity roles.
/// </summary>
public sealed class CrmDbContext(DbContextOptions<CrmDbContext> options, CompanyScope companyScope)
    : IdentityUserContext<AppUser, Guid>(options)
{
    /// <summary>Name of the query filter that isolates companies; only cross-company system code may ignore it.</summary>
    public const string CompanyFilter = "Company";

    public CompanyScope CompanyScope { get; } = companyScope;

    /// <summary>Read by the company query filter on every query, so it always reflects the current scope.</summary>
    internal Guid? CurrentCompanyId => CompanyScope.CompanyId;

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();

    /// <summary>
    /// Users of the current company. Identity's own lookups (sign-in by email, security stamp checks)
    /// run before a company is known, so <see cref="AppUser"/> carries no global filter; application
    /// code reads users through this property instead of <c>Users</c>.
    /// </summary>
    public IQueryable<AppUser> CompanyUsers => Users.Where(u => u.CompanyId == CurrentCompanyId);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasPostgresExtension("citext");
        builder.ApplyConfigurationsFromAssembly(typeof(CrmDbContext).Assembly);

        // Users are company-owned (so the interceptor guards their writes) but carry no read filter: see CompanyUsers.
        var filtered = builder.Model.GetEntityTypes()
            .Where(e => typeof(ICompanyOwned).IsAssignableFrom(e.ClrType) && e.ClrType != typeof(AppUser));
        foreach (var entity in filtered)
        {
            ApplyCompanyFilterMethod.MakeGenericMethod(entity.ClrType).Invoke(this, [builder]);
        }
    }

    private static readonly MethodInfo ApplyCompanyFilterMethod =
        typeof(CrmDbContext).GetMethod(nameof(ApplyCompanyFilter), BindingFlags.NonPublic | BindingFlags.Instance)!;

    private void ApplyCompanyFilter<TEntity>(ModelBuilder builder) where TEntity : class, ICompanyOwned =>
        builder.Entity<TEntity>().HasQueryFilter(CompanyFilter, e => e.CompanyId == CurrentCompanyId);
}
