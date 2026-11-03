using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;

namespace OutsourceCrm.Api.Infrastructure.Persistence;

/// <summary>
/// The single EF Core context. It derives from <see cref="IdentityUserContext{TUser,TKey}"/> rather than
/// <c>IdentityDbContext</c> because roles are this system's own (ADR 0002), not ASP.NET Core Identity roles.
/// </summary>
public sealed class CrmDbContext(DbContextOptions<CrmDbContext> options) : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<Company> Companies => Set<Company>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(CrmDbContext).Assembly);
    }
}
