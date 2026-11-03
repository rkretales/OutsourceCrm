using OutsourceCrm.Api.Features.Contracts;

namespace OutsourceCrm.Api.Features.Demo;

public sealed record DemoRate(string RoleTitle, BillingModel Model, decimal Rate);

/// <summary>
/// A demo contract, dated relative to the day the demo is seeded so that renewals stay due whenever it is
/// run: it started on the first of the month <paramref name="StartedMonthsAgo"/> months back and ends
/// <paramref name="EndsInDays"/> days from today (null for open-ended).
/// </summary>
public sealed record DemoContract(
    DemoCompany Company, string Client, string Reference, int StartedMonthsAgo, int? EndsInDays, bool AutoRenew, int PaymentTermsDays,
    DemoRate[] Rates);

public static class DemoContracts
{
    private const BillingModel Seat = BillingModel.PerSeatMonthly;
    private const BillingModel Hourly = BillingModel.Hourly;

    public static IReadOnlyList<DemoContract> All { get; } =
    [
        new(DemoAccounts.HarborPine, DemoClients.Brightwater, "MSA-2025-003", 18, 45, AutoRenew: true, 30,
            [new("Customer Support Agent", Seat, 1850m), new("Team Lead", Seat, 2600m), new("QA Analyst", Hourly, 14.50m)]),
        new(DemoAccounts.HarborPine, "Northgate Health", "MSA-2025-007", 14, 210, AutoRenew: false, 45,
            [new("Medical Billing Specialist", Seat, 2100m), new("Patient Support Agent", Seat, 1750m)]),
        new(DemoAccounts.HarborPine, "Kestrel Retail Group", "MSA-2024-012", 23, 20, AutoRenew: false, 30,
            [new("Customer Support Agent", Seat, 1800m), new("Chat Support Agent", Hourly, 11.75m)]),
        new(DemoAccounts.HarborPine, "Halden Insurance", "MSA-2025-010", 10, null, AutoRenew: false, 30,
            [new("Claims Processor", Seat, 2250m), new("Senior Developer", Seat, 4200m)]),
        new(DemoAccounts.HarborPine, "Copperline Telecom", "MSA-2025-015", 8, 80, AutoRenew: true, 30,
            [new("Technical Support Agent", Seat, 1950m), new("Team Lead", Seat, 2650m)]),
        new(DemoAccounts.HarborPine, "Fairway Property Management", "MSA-2026-002", 6, 365, AutoRenew: true, 14,
            [new("Virtual Assistant", Seat, 1600m), new("Bookkeeper", Hourly, 16m)]),
        new(DemoAccounts.Meridian, "Bramble & Co Accounting", "MER-0041", 12, 150, AutoRenew: true, 30,
            [new("Paralegal", Seat, 2400m), new("Bookkeeper", Hourly, 14m)]),
        new(DemoAccounts.Meridian, "Seaview Hotels Group", "MER-0047", 9, 55, AutoRenew: false, 30,
            [new("Reservations Agent", Seat, 1650m)]),
    ];
}
