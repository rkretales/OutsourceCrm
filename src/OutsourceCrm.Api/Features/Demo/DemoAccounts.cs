namespace OutsourceCrm.Api.Features.Demo;

public sealed class DemoOptions
{
    public const string Section = "Demo";

    /// <summary>Seeds the demo companies and exposes one-click demo sign-in. Never enable it against real data.</summary>
    public bool Enabled { get; set; }
}

public sealed record DemoCompany(Guid Id, string Name, string TimeZoneId, string Currency);

/// <summary>A demo person. <paramref name="Client"/> is set for client portal users and names their client.</summary>
public sealed record DemoAccount(DemoCompany Company, string Email, string DisplayName, string Role, string? Client = null);

/// <summary>The fictional companies and people the demo seed creates. Demo sign-in accepts only these emails.</summary>
public static class DemoAccounts
{
    /// <summary>Also accepted by the normal sign-in form, so the demo can be shown without the one-click buttons.</summary>
    public const string Password = "Demo-Password-2026";

    public static readonly DemoCompany HarborPine =
        new(Guid.Parse("01926b00-0000-7000-8000-000000000001"), "Harbor & Pine Outsourcing", "Asia/Manila", "USD");

    public static readonly DemoCompany Meridian =
        new(Guid.Parse("01926b00-0000-7000-8000-000000000002"), "Meridian Talent Partners", "Europe/London", "GBP");

    public static IReadOnlyList<DemoCompany> Companies { get; } = [HarborPine, Meridian];

    public static IReadOnlyList<DemoAccount> Internal { get; } =
    [
        new(HarborPine, "owner@harborpine.demo", "Margaret Hale", "Owner"),
        new(HarborPine, "admin@harborpine.demo", "Daniel Osei", "Admin"),
        new(HarborPine, "accounts@harborpine.demo", "Priya Natarajan", "Account Manager"),
        new(HarborPine, "sales@harborpine.demo", "Tom Whitaker", "Sales"),
        new(HarborPine, "recruiting@harborpine.demo", "Lucia Moreno", "Recruiter"),
        new(HarborPine, "finance@harborpine.demo", "Henrik Larsen", "Finance"),
        new(HarborPine, "support@harborpine.demo", "Grace Okafor", "Support Agent"),
        new(Meridian, "owner@meridiantalent.demo", "Samuel Brandt", "Owner"),
    ];

    public static IReadOnlyList<DemoAccount> Portal { get; } =
    [
        new(HarborPine, "rosa.field@brightwater.demo", "Rosa Field", "Client Admin", DemoClients.Brightwater),
        new(HarborPine, "ken.ito@brightwater.demo", "Ken Ito", "Client Finance", DemoClients.Brightwater),
    ];

    public static IReadOnlyList<DemoAccount> All { get; } = [.. Internal, .. Portal];

    public static DemoAccount? Find(string email) =>
        All.FirstOrDefault(a => string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase));
}
