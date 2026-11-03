using OutsourceCrm.Api.Features.Recruitment;

namespace OutsourceCrm.Api.Features.Demo;

public sealed record DemoCandidate(string FullName, string Email, string Headline);

/// <summary>One candidate's application to a demo request, and how far it has got.</summary>
public sealed record DemoApplication(string Candidate, ApplicationStage Stage, bool ClientApproved = false, string? Reason = null);

public sealed record DemoHeadcountRequest(string Client, string RoleTitle, int Positions, DemoApplication[] Applications);

/// <summary>Harbor &amp; Pine's recruitment in progress. Brightwater's candidates are what the demo portal users approve.</summary>
public static class DemoRecruitment
{
    public static IReadOnlyList<DemoCandidate> Candidates { get; } =
    [
        new("Maya Lindqvist", "maya.lindqvist@people.demo", "Support team lead, 6 years in logistics"),
        new("Jonah Reyes", "jonah.reyes@people.demo", "Customer support, bilingual English and Spanish"),
        new("Ana Costa", "ana.costa@people.demo", "Chat and email support, 3 years"),
        new("Tomasz Nowak", "tomasz.nowak@people.demo", "Contact centre agent, 1 year"),
        new("Priyanka Shah", "priyanka.shah@people.demo", "Claims processing, 4 years in insurance"),
        new("Lucas Moreau", "lucas.moreau@people.demo", "Insurance operations graduate"),
        new("Elena Petrova", "elena.petrova@people.demo", "Medical billing specialist, certified coder"),
        new("Kwame Mensah", "kwame.mensah@people.demo", "Technical support, networking certificate"),
    ];

    public static IReadOnlyList<DemoHeadcountRequest> Requests { get; } =
    [
        new(DemoClients.Brightwater, "Customer Support Agent", 3,
        [
            new("Maya Lindqvist", ApplicationStage.SubmittedToClient),
            new("Jonah Reyes", ApplicationStage.ClientInterview, ClientApproved: true),
            new("Ana Costa", ApplicationStage.Screening),
            new("Tomasz Nowak", ApplicationStage.Rejected, Reason: "Needs more contact-centre experience"),
        ]),
        new("Halden Insurance", "Claims Processor", 2,
        [
            new("Priyanka Shah", ApplicationStage.InternalInterview),
            new("Lucas Moreau", ApplicationStage.Sourced),
        ]),
        new("Northgate Health", "Medical Billing Specialist", 1, [new("Elena Petrova", ApplicationStage.Offer, ClientApproved: true)]),
        new("Copperline Telecom", "Technical Support Agent", 2, [new("Kwame Mensah", ApplicationStage.Screening)]),
    ];
}
