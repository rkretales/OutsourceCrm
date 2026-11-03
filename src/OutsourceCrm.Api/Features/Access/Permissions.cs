namespace OutsourceCrm.Api.Features.Access;

/// <summary>One capability a role can grant. The catalogue is fixed in code (ADR 0002).</summary>
public sealed record Permission(string Name, string Area, UserKind Kind, string Description);

/// <summary>
/// The permission catalogue. Endpoints check these names, never role names, so a company can rename
/// roles or build its own without breaking anything.
/// </summary>
public static class Permissions
{
    public const string ClientsView = "clients.view";
    public const string ClientsManage = "clients.manage";
    public const string PipelineView = "pipeline.view";
    public const string PipelineManage = "pipeline.manage";
    public const string ContractsView = "contracts.view";
    public const string ContractsManage = "contracts.manage";
    public const string RatesView = "rates.view";
    public const string RecruitmentView = "recruitment.view";
    public const string RecruitmentManage = "recruitment.manage";
    public const string StaffView = "staff.view";
    public const string StaffManage = "staff.manage";
    public const string TimesheetsView = "timesheets.view";
    public const string TimesheetsManage = "timesheets.manage";
    public const string InvoicesView = "invoices.view";
    public const string InvoicesManage = "invoices.manage";
    public const string InvoicesIssue = "invoices.issue";
    public const string RequestsView = "requests.view";
    public const string RequestsManage = "requests.manage";
    public const string ReportsOperational = "reports.operational";
    public const string ReportsFinancial = "reports.financial";
    public const string AdminUsers = "admin.users";
    public const string AdminRoles = "admin.roles";
    public const string AdminSettings = "admin.settings";

    public const string PortalTeamView = "portal.team.view";
    public const string PortalTimesheetsApprove = "portal.timesheets.approve";
    public const string PortalInvoicesView = "portal.invoices.view";
    public const string PortalRequestsManage = "portal.requests.manage";
    public const string PortalHeadcountRequest = "portal.headcount.request";
    public const string PortalUsersManage = "portal.users.manage";

    public static IReadOnlyList<Permission> All { get; } =
    [
        InternalPermission(ClientsView, "Clients", "See clients, their contacts and account teams."),
        InternalPermission(ClientsManage, "Clients", "Create and edit clients, contacts, account teams and portal users."),
        InternalPermission(PipelineView, "Pipeline", "See deals and the sales forecast."),
        InternalPermission(PipelineManage, "Pipeline", "Create deals, move them between stages, win and lose them."),
        InternalPermission(ContractsView, "Contracts", "See contracts, terms and renewals."),
        InternalPermission(ContractsManage, "Contracts", "Create and edit contracts and rate lines."),
        InternalPermission(RatesView, "Contracts", "See bill rates, staff cost and margin wherever they appear."),
        InternalPermission(RecruitmentView, "Recruitment", "See headcount requests, candidates and applications."),
        InternalPermission(RecruitmentManage, "Recruitment", "Manage headcount requests, candidates and application stages, and hire."),
        InternalPermission(StaffView, "Staff", "See staff members, deployments and the bench."),
        InternalPermission(StaffManage, "Staff", "Edit staff members and start, end or cancel deployments."),
        InternalPermission(TimesheetsView, "Timesheets", "See timesheets."),
        InternalPermission(TimesheetsManage, "Timesheets", "Enter timesheets and submit them for client approval."),
        InternalPermission(InvoicesView, "Invoices", "See invoices."),
        InternalPermission(InvoicesManage, "Invoices", "Run invoicing and edit draft invoices."),
        InternalPermission(InvoicesIssue, "Invoices", "Issue, void and record payment against invoices."),
        InternalPermission(RequestsView, "Requests", "See client requests and their SLA status."),
        InternalPermission(RequestsManage, "Requests", "Reply to, assign and change the status of client requests."),
        InternalPermission(ReportsOperational, "Reports", "See workforce and account health dashboards."),
        InternalPermission(ReportsFinancial, "Reports", "See revenue, margin and receivables dashboards."),
        InternalPermission(AdminUsers, "Administration", "Invite users, change their roles and deactivate them."),
        InternalPermission(AdminRoles, "Administration", "Create and edit roles."),
        InternalPermission(AdminSettings, "Administration", "Change company settings such as tax rate and SLA targets."),

        PortalPermission(PortalTeamView, "Portal", "See the staff deployed to the client."),
        PortalPermission(PortalTimesheetsApprove, "Portal", "Approve or reject timesheets."),
        PortalPermission(PortalInvoicesView, "Portal", "See the client's invoices."),
        PortalPermission(PortalRequestsManage, "Portal", "Raise and reply to requests."),
        PortalPermission(PortalHeadcountRequest, "Portal", "Request headcount and approve or decline candidates."),
        PortalPermission(PortalUsersManage, "Portal", "Invite colleagues to the portal."),
    ];

    public static IReadOnlyList<Permission> Internal { get; } = [.. All.Where(p => p.Kind == UserKind.Internal)];

    public static IReadOnlyList<Permission> Portal { get; } = [.. All.Where(p => p.Kind == UserKind.Portal)];

    public static Permission? Find(string name) => All.FirstOrDefault(p => p.Name == name);

    private static Permission InternalPermission(string name, string area, string description) => new(name, area, UserKind.Internal, description);

    private static Permission PortalPermission(string name, string area, string description) => new(name, area, UserKind.Portal, description);
}
