using System.Net;
using OutsourceCrm.IntegrationTests.Support;

namespace OutsourceCrm.IntegrationTests.Clients;

public sealed class ContactTests(ApiFactory api)
{
    [Fact]
    public async Task Contacts_are_listed_for_their_client_with_one_primary_contact()
    {
        var (sales, client) = await ClientWithSalesAsync();

        var rosa = await AddContactAsync(sales, client, "Rosa Field", isPrimary: true);
        var ken = await AddContactAsync(sales, client, "Ken Ito", isPrimary: true);

        var contacts = await (await sales.GetAsync($"/api/clients/{client}/contacts")).ShouldBeJsonAsync();
        var primary = contacts.EnumerateArray().Where(c => c.GetProperty("isPrimary").GetBoolean()).Select(c => c.GetProperty("id").GetGuid());
        primary.ShouldBe([ken]);
        contacts.EnumerateArray().Select(c => c.GetProperty("id").GetGuid()).ShouldBe([ken, rosa]);
        sales.Dispose();
    }

    [Fact]
    public async Task A_contact_can_be_edited_and_removed()
    {
        var (sales, client) = await ClientWithSalesAsync();
        var contact = await AddContactAsync(sales, client, "Rosa Field");

        (await sales.PatchAsync($"/api/contacts/{contact}", new { jobTitle = "Head of Operations", phone = "+61 2 5550 1234" }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var edited = (await (await sales.GetAsync($"/api/clients/{client}/contacts")).ShouldBeJsonAsync()).EnumerateArray().Single();
        edited.GetProperty("jobTitle").GetString().ShouldBe("Head of Operations");

        (await sales.DeleteAsync($"/api/contacts/{contact}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await (await sales.GetAsync($"/api/clients/{client}/contacts")).ShouldBeJsonAsync()).GetArrayLength().ShouldBe(0);
        sales.Dispose();
    }

    [Fact]
    public async Task Contacts_of_a_client_outside_the_users_data_scope_are_not_found()
    {
        var company = await api.CreateCompanyAsync();
        var priya = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var omar = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        using var sales = await api.SignInAsync(company, "Sales");
        var omarsClient = await sales.CreateClientAsync("Acme Retail", omar.Id);
        var contact = await AddContactAsync(sales, omarsClient, "Rosa Field");
        using var session = await ApiSession.SignInAsync(api, priya.Email!);

        await (await session.GetAsync($"/api/clients/{omarsClient}/contacts")).ShouldBeProblemAsync(HttpStatusCode.NotFound);
        await (await session.PatchAsync($"/api/contacts/{contact}", new { jobTitle = "Changed" })).ShouldBeProblemAsync(HttpStatusCode.NotFound);
        await (await session.DeleteAsync($"/api/contacts/{contact}")).ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_contact_email_must_be_an_email_address()
    {
        var (sales, client) = await ClientWithSalesAsync();

        var response = await sales.PostAsync($"/api/clients/{client}/contacts", new { name = "Rosa Field", email = "not an email" });

        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        sales.Dispose();
    }

    private async Task<(ApiSession Sales, Guid Client)> ClientWithSalesAsync()
    {
        var company = await api.CreateCompanyAsync();
        var manager = await api.CreateInternalUserAsync(company, roles: ["Account Manager"]);
        var sales = await api.SignInAsync(company, "Sales");
        return (sales, await sales.CreateClientAsync("Brightwater Logistics", manager.Id));
    }

    private static async Task<Guid> AddContactAsync(ApiSession session, Guid client, string name, bool isPrimary = false)
    {
        var created = await (await session.PostAsync($"/api/clients/{client}/contacts", new
        {
            name, email = $"{name.Replace(" ", ".", StringComparison.Ordinal).ToLowerInvariant()}@client.example", isPrimary,
        })).ShouldBeJsonAsync(HttpStatusCode.Created);
        return created.GetProperty("id").GetGuid();
    }
}
