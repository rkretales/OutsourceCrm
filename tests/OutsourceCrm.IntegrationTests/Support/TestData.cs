using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.IntegrationTests.Support;

/// <summary>
/// Arranges state that has no API of its own (companies are created by an operator, not over HTTP).
/// Every call makes uniquely named records, so tests never collide in the shared database.
/// </summary>
public static class TestData
{
    public const string Password = "Correct-Horse-9";

    public static async Task<Company> CreateCompanyAsync(this WebApplicationFactory<Program> api, string? name = null)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var provisioning = scope.ServiceProvider.GetRequiredService<CompanyProvisioning>();
        return await provisioning.CreateAsync(name ?? $"Company {Guid.NewGuid():N}", "UTC", "USD");
    }

    public static async Task<AppUser> CreateInternalUserAsync(
        this WebApplicationFactory<Program> api, Company company, string? displayName = null, string[]? roles = null)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = AppUser.CreateInternal(company.Id, $"{Guid.NewGuid():N}@example.test", displayName ?? "Test User");
        var result = await users.CreateAsync(user, Password);
        result.Succeeded.ShouldBeTrue(string.Join(", ", result.Errors.Select(e => e.Description)));
        await scope.AssignRolesAsync(company, user, roles ?? []);
        return user;
    }

    public static async Task DeactivateAsync(this WebApplicationFactory<Program> api, AppUser user)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        using var _ = scope.ServiceProvider.GetRequiredService<CrmDbContext>().CompanyScope.Enter(user.CompanyId);
        var stored = await users.FindByIdAsync(user.Id.ToString());
        stored.ShouldNotBeNull().Deactivate();
        (await users.UpdateAsync(stored)).Succeeded.ShouldBeTrue();
    }

    public static async Task<List<Guid>> RoleIdsAsync(this WebApplicationFactory<Program> api, Company company)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
        using var _ = db.CompanyScope.Enter(company.Id);
        return await db.Roles.Select(r => r.Id).ToListAsync();
    }

    private static async Task AssignRolesAsync(this AsyncServiceScope scope, Company company, AppUser user, string[] roleNames)
    {
        var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
        using var _ = db.CompanyScope.Enter(company.Id);
        var roles = await db.Roles.Where(r => roleNames.Contains(r.Name)).ToListAsync();
        roles.Count.ShouldBe(roleNames.Length, $"Unknown role in [{string.Join(", ", roleNames)}]");
        foreach (var role in roles)
        {
            db.UserRoles.Add(UserRole.Assign(user.Id, role));
        }

        await db.SaveChangesAsync();
    }
}
