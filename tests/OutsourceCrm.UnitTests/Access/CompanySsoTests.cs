using OutsourceCrm.Api.Features.Access;

namespace OutsourceCrm.UnitTests.Access;

public sealed class CompanySsoTests
{
    private static readonly Guid CompanyId = Guid.CreateVersion7();

    [Fact]
    public void An_active_staff_account_may_sign_in_through_company_sso()
    {
        var user = Accepted(AppUser.CreateInternal(CompanyId, "dana@harborpine.test", "Dana Reyes"));

        user.CanUseCompanySso.ShouldBeTrue();
    }

    [Fact]
    public void An_invitation_not_yet_accepted_cannot_be_skipped_through_company_sso()
    {
        var user = AppUser.CreateInternal(CompanyId, "dana@harborpine.test", "Dana Reyes");

        user.CanUseCompanySso.ShouldBeFalse();
    }

    [Fact]
    public void Portal_users_sign_in_with_their_own_password_not_the_company_sso()
    {
        var user = Accepted(AppUser.CreatePortal(CompanyId, Guid.CreateVersion7(), "rosa@client.test", "Rosa Field"));

        user.CanUseCompanySso.ShouldBeFalse();
    }

    [Fact]
    public void A_deactivated_account_cannot_sign_in_through_company_sso()
    {
        var user = Accepted(AppUser.CreateInternal(CompanyId, "dana@harborpine.test", "Dana Reyes"));
        user.Deactivate();

        user.CanUseCompanySso.ShouldBeFalse();
    }

    private static AppUser Accepted(AppUser user)
    {
        user.PasswordHash = "hash";
        return user;
    }
}
