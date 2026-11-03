using OutsourceCrm.Api.Features.Clients;

namespace OutsourceCrm.Api.Features.Demo;

public sealed record DemoContact(string Name, string JobTitle, string Email, bool IsPrimary = false);

/// <summary>A fictional client. People are named by their demo account email.</summary>
public sealed record DemoClient(
    DemoCompany Company,
    string Name,
    ClientStatus Status,
    string Industry,
    string Country,
    string AccountManager,
    string[] Team,
    DemoContact[] Contacts);

/// <summary>The demo companies' clients. The names are invented; any resemblance to a real business is accidental.</summary>
public static class DemoClients
{
    public const string Brightwater = "Brightwater Logistics";

    private const string Priya = "accounts@harborpine.demo";
    private const string Margaret = "owner@harborpine.demo";
    private const string Tom = "sales@harborpine.demo";
    private const string Grace = "support@harborpine.demo";
    private const string Samuel = "owner@meridiantalent.demo";

    public static IReadOnlyList<DemoClient> All { get; } =
    [
        new(DemoAccounts.HarborPine, Brightwater, ClientStatus.Active, "Logistics", "AU", Priya, [Grace],
        [
            new("Rosa Field", "Head of Operations", "rosa.field@brightwater.demo", IsPrimary: true),
            new("Ken Ito", "Finance Manager", "ken.ito@brightwater.demo"),
        ]),
        new(DemoAccounts.HarborPine, "Northgate Health", ClientStatus.Active, "Healthcare", "GB", Priya, [Grace],
            [new("Alice Morgan", "Patient Services Director", "alice.morgan@northgate.demo", IsPrimary: true)]),
        new(DemoAccounts.HarborPine, "Kestrel Retail Group", ClientStatus.Active, "Retail", "US", Priya, [],
            [new("Dev Patel", "VP Customer Experience", "dev.patel@kestrel.demo", IsPrimary: true)]),
        new(DemoAccounts.HarborPine, "Halden Insurance", ClientStatus.Active, "Insurance", "US", Margaret, [Grace],
            [new("Laura Brennan", "Claims Operations Lead", "laura.brennan@halden.demo", IsPrimary: true)]),
        new(DemoAccounts.HarborPine, "Copperline Telecom", ClientStatus.Active, "Telecommunications", "NZ", Margaret, [],
            [new("Tama Ngata", "Support Centre Manager", "tama.ngata@copperline.demo", IsPrimary: true)]),
        new(DemoAccounts.HarborPine, "Fairway Property Management", ClientStatus.Active, "Real estate", "AU", Margaret, [],
            [new("Sophie Clarke", "General Manager", "sophie.clarke@fairway.demo", IsPrimary: true)]),
        new(DemoAccounts.HarborPine, "Tallis Education", ClientStatus.Prospect, "Education", "GB", Tom, [Priya],
            [new("Owen Price", "Director of Student Services", "owen.price@tallis.demo", IsPrimary: true)]),
        new(DemoAccounts.HarborPine, "Orchard Lane Foods", ClientStatus.Prospect, "Food and beverage", "CA", Tom, [],
            [new("Claire Dubois", "Operations Director", "claire.dubois@orchardlane.demo", IsPrimary: true)]),

        new(DemoAccounts.Meridian, "Bramble & Co Accounting", ClientStatus.Active, "Professional services", "GB", Samuel, [],
            [new("Hugh Bramble", "Managing Partner", "hugh@bramble.demo", IsPrimary: true)]),
        new(DemoAccounts.Meridian, "Seaview Hotels Group", ClientStatus.Active, "Hospitality", "IE", Samuel, [],
            [new("Niamh Kelly", "Head of Reservations", "niamh.kelly@seaview.demo", IsPrimary: true)]),
        new(DemoAccounts.Meridian, "Northlight Software", ClientStatus.Prospect, "Software", "DE", Samuel, [],
            [new("Jonas Weber", "CTO", "jonas.weber@northlight.demo", IsPrimary: true)]),
    ];
}
