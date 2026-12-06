import { Outlet, createFileRoute, redirect } from '@tanstack/react-router'
import { meQuery } from '@/features/auth/session'
import { AppShell, type NavSection } from '@/features/shell/AppShell'

const sections: NavSection[] = [
  {
    items: [
      { label: 'Home', to: '/portal', icon: 'home' },
      { label: 'Your team', to: '/portal/team', permission: 'portal.team.view', icon: 'users' },
      { label: 'Timesheets', to: '/portal/timesheets', permission: 'portal.timesheets.approve', icon: 'clock' },
      { label: 'Invoices', to: '/portal/invoices', permission: 'portal.invoices.view', icon: 'receipt' },
      { label: 'Requests', to: '/portal/requests', permission: 'portal.requests.manage', icon: 'inbox' },
    ],
  },
  {
    title: 'Hiring',
    items: [
      { label: 'Headcount requests', to: '/portal/headcount', permission: 'portal.headcount.request', icon: 'userPlus' },
      { label: 'Candidates', to: '/portal/candidates', permission: 'portal.headcount.request', icon: 'idCard' },
    ],
  },
  { title: 'Administration', items: [{ label: 'Portal users', to: '/portal/users', permission: 'portal.users.manage', icon: 'userCog' }] },
]

/** The client portal. Internal users are sent to the internal app. */
export const Route = createFileRoute('/portal')({
  beforeLoad: async ({ context }) => {
    const me = await context.queryClient.ensureQueryData(meQuery)
    if (!me) throw redirect({ to: '/sign-in' })
    if (me.kind !== 'Portal') throw redirect({ to: '/' })
  },
  component: () => (
    <AppShell navLabel="Portal" mode="portal" sections={sections}>
      <Outlet />
    </AppShell>
  ),
})
