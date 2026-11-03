using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Access;

/// <summary>Creates a company with its default roles. Companies have no sign-up page; operators and the seed call this.</summary>
public sealed class CompanyProvisioning(CrmDbContext db)
{
    public async Task<Company> CreateAsync(string name, string timeZoneId, string currency, CancellationToken ct)
    {
        var company = Company.Create(name, timeZoneId, currency);
        db.Companies.Add(company);
        using (db.CompanyScope.Enter(company.Id))
        {
            db.Roles.AddRange(DefaultRoles.For(company.Id));
            await db.SaveChangesAsync(ct);
        }

        return company;
    }
}
