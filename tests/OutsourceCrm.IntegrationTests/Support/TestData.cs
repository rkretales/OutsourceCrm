using Microsoft.AspNetCore.Identity;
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

    public static async Task<Company> CreateCompanyAsync(this ApiFactory api, string? name = null)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
        var company = Company.Create(name ?? $"Company {Guid.NewGuid():N}", "UTC");
        db.Companies.Add(company);
        await db.SaveChangesAsync();
        return company;
    }

    public static async Task<AppUser> CreateInternalUserAsync(this ApiFactory api, Company company, string? displayName = null)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = AppUser.CreateInternal(company.Id, $"{Guid.NewGuid():N}@example.test", displayName ?? "Test User");
        var result = await users.CreateAsync(user, Password);
        result.Succeeded.ShouldBeTrue(string.Join(", ", result.Errors.Select(e => e.Description)));
        return user;
    }

    public static async Task DeactivateAsync(this ApiFactory api, AppUser user)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var stored = await users.FindByIdAsync(user.Id.ToString());
        stored.ShouldNotBeNull().Deactivate();
        (await users.UpdateAsync(stored)).Succeeded.ShouldBeTrue();
    }
}
