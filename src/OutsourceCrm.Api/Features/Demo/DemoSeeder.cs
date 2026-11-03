using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Demo;

/// <summary>
/// Creates the demo companies and their people. Safe to run repeatedly: anything that already exists
/// is left alone, so it runs on every <c>migrate</c> when demo mode is on.
/// </summary>
public sealed partial class DemoSeeder(CrmDbContext db, CompanyProvisioning provisioning, UserManager<AppUser> users, ILogger<DemoSeeder> logger)
{
    public async Task SeedAsync(CancellationToken ct)
    {
        foreach (var company in DemoAccounts.Companies)
        {
            if (!await db.Companies.AnyAsync(c => c.Id == company.Id, ct))
            {
                await provisioning.CreateAsync(company.Name, company.TimeZoneId, company.Currency, company.Id, ct);
                LogSeededCompany(logger, company.Name);
            }
        }

        foreach (var account in DemoAccounts.Internal)
        {
            await EnsureUserAsync(account, AppUser.CreateInternal(account.Company.Id, account.Email, account.DisplayName), ct);
        }
    }

    private async Task EnsureUserAsync(DemoAccount account, AppUser user, CancellationToken ct)
    {
        if (await users.FindByEmailAsync(account.Email) is not null)
        {
            return;
        }

        var created = await users.CreateAsync(user, DemoAccounts.Password);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException($"Could not seed {account.Email}: {string.Join(" ", created.Errors.Select(e => e.Description))}");
        }

        using (db.CompanyScope.Enter(account.Company.Id))
        {
            var role = await db.Roles.SingleAsync(r => r.Name == account.Role, ct);
            db.UserRoles.Add(UserRole.Assign(user.Id, role));
            await db.SaveChangesAsync(ct);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded demo company {Company}")]
    private static partial void LogSeededCompany(ILogger logger, string company);
}
