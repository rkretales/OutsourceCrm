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
        // The year behind: deals won and lost, so the sales dashboard has a history.
        new(DemoAccounts.HarborPine, DemoClients.Brightwater, DealKind.Expansion, "Peak season support", Priya, 4, "Customer Support Agent", 1850m,
            DealStage.Won, -300),
        new(DemoAccounts.HarborPine, "Northgate Health", DealKind.Expansion, "Billing backlog", Margaret, 3, "Medical Billing Specialist", 2100m,
            DealStage.Won, -240),
        new(DemoAccounts.HarborPine, "Halden Insurance", DealKind.Expansion, "Claims surge team", Margaret, 4, "Claims Processor", 2250m,
            DealStage.Won, -150),
        new(DemoAccounts.HarborPine, "Copperline Telecom", DealKind.Expansion, "Overnight support", Margaret, 3, "Technical Support Agent", 1950m,
            DealStage.Lost, -120, LostReason: "Chose an in-house night shift"),
        new(DemoAccounts.HarborPine, "Kestrel Retail Group", DealKind.Expansion, "Returns desk", Priya, 3, "Customer Support Agent", 1800m,
            DealStage.Won, -75),
        new(DemoAccounts.HarborPine, DemoClients.Brightwater, DealKind.Expansion, "Second QA analyst", Priya, 1, "QA Analyst", 2400m,
            DealStage.Won, -45),
        new(DemoAccounts.HarborPine, "Halden Insurance", DealKind.Expansion, "Developer for the claims portal", Margaret, 1, "Senior Developer", 4200m,
            DealStage.Lost, -30, LostReason: "Project postponed to next year"),
    ];
}
