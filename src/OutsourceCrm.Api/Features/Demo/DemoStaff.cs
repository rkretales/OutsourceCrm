namespace OutsourceCrm.Api.Features.Demo;

/// <summary>Seats a demo client fills: how many people in a role, all placed when the contract's rate began or soon after.</summary>
public sealed record DemoSeats(DemoCompany Company, string Client, string RoleTitle, int People);

/// <summary>
/// The demo companies' staff. Names are drawn in order from <see cref="Names"/>; each person costs the company a
/// share of the client's rate, so margins look like an outsourcing business's.
/// </summary>
public static class DemoStaff
{
    /// <summary>What a person costs as a share of the monthly rate they are billed at.</summary>
    public const decimal CostShare = 0.52m;

    public static IReadOnlyList<DemoSeats> Seats { get; } =
    [
        new(DemoAccounts.HarborPine, DemoClients.Brightwater, "Customer Support Agent", 4),
        new(DemoAccounts.HarborPine, DemoClients.Brightwater, "Team Lead", 1),
        new(DemoAccounts.HarborPine, "Northgate Health", "Medical Billing Specialist", 2),
        new(DemoAccounts.HarborPine, "Northgate Health", "Patient Support Agent", 2),
        new(DemoAccounts.HarborPine, "Kestrel Retail Group", "Customer Support Agent", 3),
        new(DemoAccounts.HarborPine, "Halden Insurance", "Claims Processor", 3),
        new(DemoAccounts.HarborPine, "Halden Insurance", "Senior Developer", 1),
        new(DemoAccounts.HarborPine, "Copperline Telecom", "Technical Support Agent", 3),
        new(DemoAccounts.HarborPine, "Copperline Telecom", "Team Lead", 1),
        new(DemoAccounts.HarborPine, "Fairway Property Management", "Virtual Assistant", 2),
        new(DemoAccounts.Meridian, "Bramble & Co Accounting", "Paralegal", 2),
        new(DemoAccounts.Meridian, "Seaview Hotels Group", "Reservations Agent", 3),
    ];

    public static IReadOnlyList<string> Names { get; } =
    [
        "Amara Okafor", "Daniel Kim", "Sofia Marquez", "Liam Byrne", "Hana Sato", "Mateo Rossi", "Chloe Martin", "Ibrahim Haddad",
        "Grace Mwangi", "Oliver Schmidt", "Aisha Rahman", "Noah Fischer", "Yuki Tanaka", "Lucia Fernandes", "Ethan Walsh", "Zara Ahmed",
        "Felix Larsen", "Mia Novak", "Samuel Adeyemi", "Elif Demir", "Rafael Gomez", "Ingrid Berg", "Kofi Asante", "Leah Cohen",
        "Arjun Mehta", "Clara Jensen", "Tomas Silva", "Nadia Petrov", "Pablo Ortiz", "Sienna Clarke",
    ];

    /// <summary>A Harbor &amp; Pine person whose placement ended, now on the bench, and one hired but not yet placed.</summary>
    public const string EndedPlacement = "Arjun Mehta";
    public const string NewHire = "Clara Jensen";
}
