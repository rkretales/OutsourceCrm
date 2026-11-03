using OutsourceCrm.Api.Features.Requests;

namespace OutsourceCrm.Api.Features.Demo;

/// <summary>What happened to a demo request after it was raised, hours after it was raised.</summary>
public abstract record DemoStep(double AfterHours);

public sealed record Reply(double AfterHours, string Body, bool Internal = false) : DemoStep(AfterHours);

public sealed record ClientReply(double AfterHours, string Body) : DemoStep(AfterHours);

public sealed record Move(double AfterHours, RequestStatus Status) : DemoStep(AfterHours);

/// <summary>A demo request raised <paramref name="HoursAgo"/> hours ago. Brightwater's are raised by its portal user, the rest by the account team.</summary>
public sealed record DemoRequest(
    string Client, string Title, RequestCategory Category, RequestPriority Priority, double HoursAgo, string Body, DemoStep[] Steps);

/// <summary>Harbor &amp; Pine's request queue: some on track, one waiting on the client, one breached, some resolved.</summary>
public static class DemoRequests
{
    public static IReadOnlyList<DemoRequest> All { get; } =
    [
        new(DemoClients.Brightwater, "Cover for a team lead on leave", RequestCategory.Replacement, RequestPriority.P2, 50,
            "Our team lead is on leave for two weeks from Monday. Can someone step in?",
            [new Reply(1.5, "Yes. We will put forward two people by tomorrow."), new Move(2, RequestStatus.InProgress)]),
        new(DemoClients.Brightwater, "Access to the new ticketing tool", RequestCategory.General, RequestPriority.P3, 120,
            "The team needs accounts on our new ticketing tool.",
            [new Reply(3, "Happy to set that up. Which licence tier should we request?"), new Move(3, RequestStatus.WaitingOnClient)]),
        new(DemoClients.Brightwater, "Copy of the September invoice", RequestCategory.BillingQuery, RequestPriority.P4, 480,
            "Could you send another copy of the September invoice?",
            [new Reply(4, "Attached in the portal under Invoices."), new Move(5, RequestStatus.Resolved)]),
        // Raised by the client and not yet answered, so its first-response target is breached.
        new(DemoClients.Brightwater, "Agent cannot sign in to the dispatch system", RequestCategory.StaffIssue, RequestPriority.P1, 3,
            "Maya is locked out of the dispatch system and orders are piling up.", []),
        new("Kestrel Retail Group", "Weekend cover for the spring sale", RequestCategory.General, RequestPriority.P2, 26,
            "We expect double the chat volume next weekend.",
            [new Reply(0.5, "Understood. Checking who can work Saturday and Sunday."), new Reply(1, "Chat agents prefer paid overtime over swapped days.", Internal: true)]),
        new("Halden Insurance", "Offboard a claims processor", RequestCategory.Offboarding, RequestPriority.P3, 240,
            "One of the claims team is moving on at the end of the month.",
            [new Reply(2, "Thanks for letting us know. We will arrange the handover."), new Move(48, RequestStatus.Resolved)]),
        new("Copperline Telecom", "Training material for new starters", RequestCategory.General, RequestPriority.P3, 96,
            "Can you share the onboarding pack you use for our support agents?", [new Reply(10, "Sending it over today.")]),
        new("Fairway Property Management", "New contact for invoices", RequestCategory.BillingQuery, RequestPriority.P4, 20,
            "Please send invoices to our new finance lead from next month.", []),
        // Earlier in the year: answered and resolved, closed since. One took too long, within the last month.
        new("Northgate Health", "Coding errors on last week's claims", RequestCategory.StaffIssue, RequestPriority.P2, 240,
            "Several claims went out with the wrong codes.", [new Reply(2, "Looking into it with the team now."), new Move(30, RequestStatus.Resolved)]),
        new(DemoClients.Brightwater, "Holiday rota for December", RequestCategory.General, RequestPriority.P3, 2200,
            "Please share who is off over the holidays.", [new Reply(4, "Rota attached."), new Move(6, RequestStatus.Resolved)]),
        new("Kestrel Retail Group", "Replacement for an agent who left", RequestCategory.Replacement, RequestPriority.P2, 3600,
            "One of the agents has resigned.", [new Reply(1, "We will have someone in place within two weeks."), new Move(20, RequestStatus.Resolved)]),
        new("Copperline Telecom", "Query on the March invoice", RequestCategory.BillingQuery, RequestPriority.P4, 5400,
            "The March invoice shows one seat more than we expected.", [new Reply(8, "A starter joined on the 28th; the line is prorated."), new Move(9, RequestStatus.Resolved)]),
        new("Halden Insurance", "Access badges for two new starters", RequestCategory.General, RequestPriority.P3, 6800,
            "Two people start on Monday and need badges.", [new Reply(3, "Requested with your facilities team."), new Move(40, RequestStatus.Resolved)]),
    ];
}
