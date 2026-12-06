import { Outlet, createFileRoute, redirect } from '@tanstack/react-router'
import { meQuery } from '@/features/auth/session'
import { AppShell, type NavSection } from '@/features/shell/AppShell'

const sections: NavSection[] = [
  { items: [{ label: 'Home', to: '/' }] },
  {
    title: 'Sales',
    items: [{ label: 'Pipeline', to: '/pipeline', permission: 'pipeline.view' }],
  },
  {
    title: 'Accounts',
    items: [
      { label: 'Clients', to: '/clients', permission: 'clients.view' },
      { label: 'Contracts', to: '/contracts', permission: 'contracts.view' },
      { label: 'Requests', to: '/requests', permission: 'requests.view' },
    ],
  },
  {
    title: 'Staff',
    items: [
      { label: 'Staff', to: '/staff', permission: 'staff.view' },
      { label: 'Bench', to: '/staff/bench', permission: 'staff.view' },
      { label: 'Timesheets', to: '/timesheets', permission: 'timesheets.view' },
    ],
  },
  {
    title: 'Billing',
    items: [{ label: 'Invoices', to: '/invoices', permission: 'invoices.view' }],
  },
  {
    title: 'Recruitment',
    items: [
      { label: 'Headcount requests', to: '/recruitment', permission: 'recruitment.view' },
      { label: 'Candidates', to: '/recruitment/candidates', permission: 'recruitment.view' },
    ],
  },
  {
    title: 'Administration',
    items: [
      { label: 'Users', to: '/settings/users', permission: 'admin.users' },
      { label: 'Roles', to: '/settings/roles', permission: 'admin.roles' },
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
