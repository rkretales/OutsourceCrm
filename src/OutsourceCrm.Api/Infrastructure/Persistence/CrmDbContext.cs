using System.Reflection;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Features.Clients;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Features.Invoicing;
using OutsourceCrm.Api.Features.Pipeline;
using OutsourceCrm.Api.Features.Recruitment;
using OutsourceCrm.Api.Features.Requests;
using OutsourceCrm.Api.Features.Staff;
using OutsourceCrm.Api.Features.Timesheets;

namespace OutsourceCrm.Api.Infrastructure.Persistence;

/// <summary>
/// The single EF Core context. It derives from <see cref="IdentityUserContext{TUser,TKey}"/> rather than
/// <c>IdentityDbContext</c> because roles are this system's own (ADR 0002), not ASP.NET Core Identity roles.
/// Two named query filters do all record-level access control: <see cref="CompanyFilter"/> (ADR 0001)
/// and <see cref="ClientFilter"/> (the data scope, ADR 0002).
/// </summary>
public sealed class CrmDbContext(DbContextOptions<CrmDbContext> options, CompanyScope companyScope, ClientScope clientScope)
    : IdentityUserContext<AppUser, Guid>(options)
{
    /// <summary>Name of the query filter that isolates companies; only cross-company system code may ignore it.</summary>
    public const string CompanyFilter = "Company";

    /// <summary>Name of the query filter that limits clients, and everything that belongs to a client, to the data scope.</summary>
    public const string ClientFilter = "Client";

    public CompanyScope CompanyScope { get; } = companyScope;

    // The filters read these properties on every query, so each query reflects the current scope.
    internal Guid? CurrentCompanyId => CompanyScope.CompanyId;
    internal ClientAccess CurrentClientAccess => clientScope.Access;
    internal Guid? CurrentUserId => clientScope.UserId;
    internal Guid? CurrentClientId => clientScope.ClientId;

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<Deal> Deals => Set<Deal>();
    public DbSet<HeadcountRequest> HeadcountRequests => Set<HeadcountRequest>();
    public DbSet<Candidate> Candidates => Set<Candidate>();
    public DbSet<Application> Applications => Set<Application>();
    public DbSet<StaffMember> StaffMembers => Set<StaffMember>();
    public DbSet<Deployment> Deployments => Set<Deployment>();
    public DbSet<Timesheet> Timesheets => Set<Timesheet>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<ClientRequest> Requests => Set<ClientRequest>();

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
        foreach (var entity in EntitiesOf<ICompanyOwned>(builder).Where(t => t != typeof(AppUser)))
        {
            ApplyFilters(nameof(ApplyCompanyFilter), entity, builder);
        }

        builder.Entity<Client>().HasQueryFilter(ClientFilter, c =>
            CurrentClientAccess == ClientAccess.All
            || (CurrentClientAccess == ClientAccess.Assigned && c.AccountTeam.Any(m => m.UserId == CurrentUserId))
            || (CurrentClientAccess == ClientAccess.OwnClient && c.Id == CurrentClientId));

        foreach (var entity in EntitiesOf<IClientOwned>(builder))
        {
            ApplyFilters(nameof(ApplyClientFilter), entity, builder);
        }
    }

    private static IEnumerable<Type> EntitiesOf<TMarker>(ModelBuilder builder) =>
        builder.Model.GetEntityTypes().Where(e => !e.IsOwned()).Select(e => e.ClrType).Where(typeof(TMarker).IsAssignableFrom);

    private void ApplyFilters(string method, Type entity, ModelBuilder builder) =>
        typeof(CrmDbContext).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)!
            .MakeGenericMethod(entity).Invoke(this, [builder]);

    private void ApplyCompanyFilter<TEntity>(ModelBuilder builder) where TEntity : class, ICompanyOwned =>
        builder.Entity<TEntity>().HasQueryFilter(CompanyFilter, e => e.CompanyId == CurrentCompanyId);

    // A record is visible when its client is: the Client filter above is applied inside this subquery too.
    private void ApplyClientFilter<TEntity>(ModelBuilder builder) where TEntity : class, IClientOwned =>
        builder.Entity<TEntity>().HasQueryFilter(ClientFilter, e =>
            CurrentClientAccess == ClientAccess.All || Clients.Any(c => c.Id == e.ClientId));
}
