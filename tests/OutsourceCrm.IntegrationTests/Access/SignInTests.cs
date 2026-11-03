using System.Net;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Access;

public sealed class SignInTests(ApiFactory api)
{
    [Fact]
    public async Task A_signed_in_user_sees_themselves_and_their_company()
    {
        var company = await api.CreateCompanyAsync("Harbor Test Co");
        var user = await api.CreateInternalUserAsync(company, "Dana Reyes");

        using var session = await ApiSession.SignInAsync(api, user.Email!);
        var me = await (await session.GetAsync("/api/me")).ShouldBeJsonAsync();

        me.GetProperty("displayName").GetString().ShouldBe("Dana Reyes");
        me.GetProperty("email").GetString().ShouldBe(user.Email);
        me.GetProperty("kind").GetString().ShouldBe("Internal");
        me.GetProperty("company").GetProperty("name").GetString().ShouldBe("Harbor Test Co");
    }

    [Fact]
    public async Task A_wrong_password_is_refused_without_saying_which_part_was_wrong()
    {
        var company = await api.CreateCompanyAsync();
        var user = await api.CreateInternalUserAsync(company);
        using var session = await ApiSession.StartAsync(api);

        var wrongPassword = await session.PostAsync("/api/auth/sign-in", new { email = user.Email, password = "not-it" });
        var unknownEmail = await session.PostAsync("/api/auth/sign-in", new { email = "nobody@example.test", password = "not-it" });

        var first = await wrongPassword.ShouldBeProblemAsync(HttpStatusCode.Unauthorized);
        var second = await unknownEmail.ShouldBeProblemAsync(HttpStatusCode.Unauthorized);
        first.GetProperty("detail").GetString().ShouldBe(second.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Without_a_session_me_is_unauthorized()
    {
        using var session = await ApiSession.StartAsync(api);

        await (await session.GetAsync("/api/me")).ShouldBeProblemAsync(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        var company = await api.CreateCompanyAsync();
        var user = await api.CreateInternalUserAsync(company);
        using var session = await ApiSession.SignInAsync(api, user.Email!);

        (await session.PostAsync("/api/auth/sign-out")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await (await session.GetAsync("/api/me")).ShouldBeProblemAsync(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_state_changing_request_without_the_antiforgery_header_is_rejected()
    {
        var company = await api.CreateCompanyAsync();
        var user = await api.CreateInternalUserAsync(company);
        using var session = await ApiSession.SignInAsync(api, user.Email!);
        session.Client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");

        var response = await session.PostAsync("/api/auth/sign-out");

        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_deactivated_user_cannot_sign_in()
    {
        var company = await api.CreateCompanyAsync();
        var user = await api.CreateInternalUserAsync(company);
        await api.DeactivateAsync(user);
        using var session = await ApiSession.StartAsync(api);

        var response = await session.PostAsync("/api/auth/sign-in", new { email = user.Email, password = TestData.Password });

        await response.ShouldBeProblemAsync(HttpStatusCode.Unauthorized);
    }
}
