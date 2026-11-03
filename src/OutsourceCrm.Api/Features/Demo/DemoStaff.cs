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
        new(DemoAccounts.HarborPine, DemoClients.Brightwater, "Customer Support Agent", 12),
        new(DemoAccounts.HarborPine, DemoClients.Brightwater, "Team Lead", 2),
        new(DemoAccounts.HarborPine, "Northgate Health", "Medical Billing Specialist", 6),
        new(DemoAccounts.HarborPine, "Northgate Health", "Patient Support Agent", 6),
        new(DemoAccounts.HarborPine, "Kestrel Retail Group", "Customer Support Agent", 9),
        new(DemoAccounts.HarborPine, "Halden Insurance", "Claims Processor", 8),
        new(DemoAccounts.HarborPine, "Halden Insurance", "Senior Developer", 2),
        new(DemoAccounts.HarborPine, "Copperline Telecom", "Technical Support Agent", 8),
        new(DemoAccounts.HarborPine, "Copperline Telecom", "Team Lead", 2),
        new(DemoAccounts.HarborPine, "Fairway Property Management", "Virtual Assistant", 4),
        new(DemoAccounts.Meridian, "Bramble & Co Accounting", "Paralegal", 5),
        new(DemoAccounts.Meridian, "Seaview Hotels Group", "Reservations Agent", 8),
        // Billed by the hour, so they keep timesheets.
        new(DemoAccounts.HarborPine, DemoClients.Brightwater, "QA Analyst", 2),
        new(DemoAccounts.HarborPine, "Kestrel Retail Group", "Chat Support Agent", 4),
        new(DemoAccounts.HarborPine, "Fairway Property Management", "Bookkeeper", 2),
        new(DemoAccounts.Meridian, "Bramble & Co Accounting", "Bookkeeper", 2),
    ];

    private static readonly string[] FirstNames =
    [
        "Amara", "Daniel", "Sofia", "Liam", "Hana", "Mateo", "Chloe", "Ibrahim", "Grace", "Oliver", "Aisha", "Noah", "Yuki", "Lucia",
        "Ethan", "Zara", "Felix", "Mia", "Samuel", "Elif", "Rafael", "Ingrid", "Kofi", "Leah", "Tomas", "Nadia", "Pablo", "Sienna",
    ];

    private static readonly string[] LastNames =
    [
        "Okafor", "Kim", "Marquez", "Byrne", "Sato", "Rossi", "Martin", "Haddad", "Mwangi", "Schmidt", "Rahman", "Fischer", "Tanaka",
        "Fernandes", "Walsh", "Ahmed", "Larsen", "Novak", "Adeyemi", "Demir", "Gomez", "Berg", "Asante", "Cohen", "Silva", "Petrov",
        "Ortiz", "Clarke", "Lindgren",
    ];

    /// <summary>The <paramref name="index"/>th demo name. Never runs out, and pairs names differently on each pass.</summary>
    public static string NameFor(int index) =>
        $"{FirstNames[index % FirstNames.Length]} {LastNames[(index + index / FirstNames.Length) % LastNames.Length]}";

    /// <summary>A Harbor &amp; Pine person whose placement ended, now on the bench, and one hired but not yet placed.</summary>
    public const string EndedPlacement = "Arjun Mehta";
    public const string NewHire = "Clara Jensen";
}
