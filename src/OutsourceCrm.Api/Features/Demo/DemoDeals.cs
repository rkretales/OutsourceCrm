using OutsourceCrm.Api.Features.Pipeline;

namespace OutsourceCrm.Api.Features.Demo;

/// <summary>
/// A demo deal, dated relative to the seeding day. An open deal expects to close <paramref name="DaysFromToday"/>
/// days out; a won or lost deal closed that many days ago (a negative number).
/// </summary>
public sealed record DemoDeal(
    DemoCompany Company, string Client, DealKind Kind, string Title, string Owner, int Seats, string RoleTitle, decimal MonthlyRate,
    DealStage Stage, int DaysFromToday, string? LostReason = null);

public static class DemoDeals
{
    private const string Tom = "sales@harborpine.demo";
    private const string Priya = "accounts@harborpine.demo";
    private const string Margaret = "owner@harborpine.demo";
    private const string Samuel = "owner@meridiantalent.demo";

    public static IReadOnlyList<DemoDeal> All { get; } =
    [
        new(DemoAccounts.HarborPine, "Tallis Education", DealKind.NewClient, "Student services desk", Tom, 6, "Customer Support Agent", 1800m,
            DealStage.Proposal, 25),
        new(DemoAccounts.HarborPine, "Orchard Lane Foods", DealKind.NewClient, "Order processing team", Tom, 4, "Order Processing Specialist", 1700m,
            DealStage.Qualified, 50),
        new(DemoAccounts.HarborPine, DemoClients.Brightwater, DealKind.Expansion, "Weekend support cover", Priya, 3, "Customer Support Agent", 1850m,
            DealStage.Negotiation, 12),
        new(DemoAccounts.HarborPine, "Halden Insurance", DealKind.Expansion, "Claims backlog team", Margaret, 5, "Claims Processor", 2250m,
            DealStage.Lead, 70),
        new(DemoAccounts.HarborPine, "Copperline Telecom", DealKind.Expansion, "Second support team lead", Margaret, 1, "Team Lead", 2650m,
            DealStage.Won, -40),
        new(DemoAccounts.HarborPine, "Fairway Property Management", DealKind.Expansion, "Bookkeeping support", Margaret, 2, "Bookkeeper", 2400m,
            DealStage.Lost, -20, LostReason: "Kept the work in-house after a budget review"),
        new(DemoAccounts.Meridian, "Northlight Software", DealKind.NewClient, "Platform engineering pod", Samuel, 4, "Senior Developer", 3900m,
            DealStage.Proposal, 30),
    ];
}
