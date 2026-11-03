using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Staff;

/// <summary>A deployment with the names people read: the staff member, the client and the role it bills.</summary>
public sealed record DeploymentResponse(
    Guid Id, Guid StaffMemberId, string StaffName, Guid ClientId, string ClientName, string RoleTitle, BillingModel BillingModel,
    DateOnly StartDate, DateOnly? EndDate, DeploymentStatus Status, EndReason? EndReason);

public static class DeploymentViews
{
    /// <summary>Joins the names in. The Client filter applies, so only deployments with clients the caller can see come back.</summary>
    public static IQueryable<DeploymentResponse> WithNames(IQueryable<Deployment> deployments, CrmDbContext db) =>
        from d in deployments
        join s in db.StaffMembers on d.StaffMemberId equals s.Id
        join c in db.Clients on d.ClientId equals c.Id
        join l in db.Set<RateLine>() on d.RateLineId equals l.Id
        select new DeploymentResponse(
            d.Id, d.StaffMemberId, s.FullName, d.ClientId, c.Name, l.RoleTitle, l.BillingModel, d.StartDate, d.EndDate, d.Status, d.EndReason);
}
