import { Outlet, createFileRoute, redirect } from '@tanstack/react-router'
import { meQuery } from '@/features/auth/session'
import { AppShell, type NavSection } from '@/features/shell/AppShell'

const sections: NavSection[] = [
  { items: [{ label: 'Home', to: '/', icon: 'home' }] },
  {
    title: 'Sales',
    items: [{ label: 'Pipeline', to: '/pipeline', permission: 'pipeline.view', icon: 'pipeline' }],
  },
  {
    title: 'Accounts',
    items: [
      { label: 'Clients', to: '/clients', permission: 'clients.view', icon: 'building' },
      { label: 'Contracts', to: '/contracts', permission: 'contracts.view', icon: 'contract' },
      { label: 'Requests', to: '/requests', permission: 'requests.view', icon: 'inbox' },
    ],
  },
  {
    title: 'Staff',
    items: [
      { label: 'Staff', to: '/staff', permission: 'staff.view', icon: 'users' },
      { label: 'Bench', to: '/staff/bench', permission: 'staff.view', icon: 'bench' },
      { label: 'Timesheets', to: '/timesheets', permission: 'timesheets.view', icon: 'clock' },
    ],
  },
  {
    title: 'Billing',
    items: [{ label: 'Invoices', to: '/invoices', permission: 'invoices.view', icon: 'receipt' }],
  },
  {
    title: 'Recruitment',
    items: [
      { label: 'Headcount requests', to: '/recruitment', permission: 'recruitment.view', icon: 'userPlus' },
      { label: 'Candidates', to: '/recruitment/candidates', permission: 'recruitment.view', icon: 'idCard' },
    ],
  },
  {
    title: 'Administration',
    items: [
      { label: 'Users', to: '/settings/users', permission: 'admin.users', icon: 'userCog' },
      { label: 'Roles', to: '/settings/roles', permission: 'admin.roles', icon: 'shield' },
    ],
  },
]

/** The internal app. Portal users are sent to the portal; signed-out visitors to sign-in. */
export const Route = createFileRoute('/_app')({
  beforeLoad: async ({ context }) => {
    const me = await context.queryClient.ensureQueryData(meQuery)
    if (!me) throw redirect({ to: '/sign-in' })
    if (me.kind === 'Portal') throw redirect({ to: '/portal' })
  },
  component: () => (
    <AppShell navLabel="Main" mode="operations" sections={sections}>
      <Outlet />
    </AppShell>
  ),
})
