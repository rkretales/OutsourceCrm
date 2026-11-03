using static OutsourceCrm.Api.Features.Access.Permissions;

namespace OutsourceCrm.Api.Features.Access;

/// <summary>The roles every new company starts with. Companies can edit all but Owner, and add their own.</summary>
public static class DefaultRoles
{
    public static IReadOnlyList<Role> For(Guid companyId) =>
    [
        Role.Create(companyId, "Owner", UserKind.Internal, DataScope.All, Internal.Select(p => p.Name), isLocked: true),
        Role.Create(companyId, "Admin", UserKind.Internal, DataScope.All, Internal.Select(p => p.Name).Where(p => p != InvoicesIssue)),
        Role.Create(companyId, "Account Manager", UserKind.Internal, DataScope.Assigned,
        [
            ClientsView, ClientsManage, ContractsView, StaffView, StaffManage, TimesheetsView, TimesheetsManage,
            RequestsView, RequestsManage, RecruitmentView, PipelineView, ReportsOperational,
        ]),
        Role.Create(companyId, "Sales", UserKind.Internal, DataScope.All,
            [PipelineView, PipelineManage, ClientsView, ClientsManage, ContractsView, ContractsManage]),
        Role.Create(companyId, "Recruiter", UserKind.Internal, DataScope.All,
            [RecruitmentView, RecruitmentManage, StaffView, ClientsView]),
        Role.Create(companyId, "Finance", UserKind.Internal, DataScope.All,
        [
            ClientsView, ContractsView, ContractsManage, RatesView, TimesheetsView, TimesheetsManage,
            InvoicesView, InvoicesManage, InvoicesIssue, ReportsOperational, ReportsFinancial,
        ]),
        Role.Create(companyId, "Support Agent", UserKind.Internal, DataScope.Assigned, [RequestsView, RequestsManage, ClientsView]),

        Role.Create(companyId, "Client Admin", UserKind.Portal, DataScope.Assigned, Permissions.Portal.Select(p => p.Name)),
        Role.Create(companyId, "Client Manager", UserKind.Portal, DataScope.Assigned,
            [PortalTeamView, PortalTimesheetsApprove, PortalRequestsManage, PortalHeadcountRequest]),
        Role.Create(companyId, "Client Finance", UserKind.Portal, DataScope.Assigned, [PortalInvoicesView, PortalTeamView]),
    ];
}
