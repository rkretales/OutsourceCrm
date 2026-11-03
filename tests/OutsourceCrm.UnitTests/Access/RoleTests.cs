using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Infrastructure;

namespace OutsourceCrm.UnitTests.Access;

public sealed class RoleTests
{
    private static readonly Guid CompanyId = Guid.CreateVersion7();

    [Fact]
    public void Every_company_starts_with_the_ten_default_roles()
    {
        var roles = DefaultRoles.For(CompanyId);

        roles.Select(r => r.Name).ShouldBe(
        [
            "Owner", "Admin", "Account Manager", "Sales", "Recruiter", "Finance", "Support Agent",
            "Client Admin", "Client Manager", "Client Finance",
        ]);
    }

    [Fact]
    public void Owner_holds_every_internal_permission_and_cannot_be_changed()
    {
        var owner = DefaultRoles.For(CompanyId).Single(r => r.Name == "Owner");

        owner.Permissions.ShouldBe(Permissions.Internal.Select(p => p.Name), ignoreOrder: true);
        owner.IsLocked.ShouldBeTrue();
    }

    [Fact]
    public void Admin_can_do_everything_except_issue_invoices()
    {
        var admin = DefaultRoles.For(CompanyId).Single(r => r.Name == "Admin");

        admin.Permissions.ShouldNotContain(Permissions.InvoicesIssue);
        admin.Permissions.Count.ShouldBe(Permissions.Internal.Count - 1);
    }

    [Fact]
    public void Account_managers_and_support_agents_only_see_their_assigned_clients()
    {
        var roles = DefaultRoles.For(CompanyId).Where(r => r.Kind == UserKind.Internal);

        roles.Where(r => r.DataScope == DataScope.Assigned).Select(r => r.Name)
            .ShouldBe(["Account Manager", "Support Agent"], ignoreOrder: true);
    }

    [Fact]
    public void Portal_roles_hold_only_portal_permissions()
    {
        var portalRoles = DefaultRoles.For(CompanyId).Where(r => r.Kind == UserKind.Portal).ToList();

        portalRoles.ShouldNotBeEmpty();
        portalRoles.SelectMany(r => r.Permissions).ShouldAllBe(p => p.StartsWith("portal."));
    }

    [Fact]
    public void A_role_cannot_mix_internal_and_portal_permissions()
    {
        var error = Should.Throw<DomainException>(() =>
            Role.Create(CompanyId, "Mixed", UserKind.Internal, DataScope.All, [Permissions.ClientsView, Permissions.PortalTeamView]));

        error.Message.ShouldContain("portal.team.view");
    }

    [Fact]
    public void A_role_cannot_hold_a_permission_that_does_not_exist()
    {
        Should.Throw<DomainException>(() =>
            Role.Create(CompanyId, "Typo", UserKind.Internal, DataScope.All, ["clients.veiw"]));
    }

    [Fact]
    public void The_widest_data_scope_wins_when_a_user_has_several_roles()
    {
        DataScopes.Widest([DataScope.Assigned, DataScope.All]).ShouldBe(DataScope.All);
        DataScopes.Widest([DataScope.Assigned]).ShouldBe(DataScope.Assigned);
    }
}
